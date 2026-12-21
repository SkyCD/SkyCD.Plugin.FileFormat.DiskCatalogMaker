using System.Threading.Tasks;
using SkyCD.SDK.Localization;
using SkyCD.SDK.Database.Catalog;
using SkyCD.SDK.Database.Catalog.Items;
using CsvHelper;
using SkyCD.Plugin.FileFormat.DiskCatalogMaker.Exceptions;
using SkyCD.Plugin.FileFormat.DiskCatalogMaker.Import;
using SkyCD.Plugin.FileFormat.DiskCatalogMaker.Models;

using SkyCD.SDK.FileFormats;
using SkyCD.SDK.FileFormats.Detection;
using SkyCD.SDK.FileFormats.Reading;
using SkyCD.Text.Encodings;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading;
using System;

namespace SkyCD.Plugin.FileFormat.DiskCatalogMaker;

/// <summary>
/// File format capability plugin for importing DiskCatalogMaker text exports.
/// </summary>
public sealed class DiskCatalogMakerPlugin : IFileReaderCapability, IContentAwareFileFormatCapability
{
    public DiskCatalogMakerPlugin(ITranslationService registry)
    {
        ArgumentNullException.ThrowIfNull(registry);
        registry.RegisterCatalog(new EmbeddedTranslationCatalog(typeof(DiskCatalogMakerPlugin).Assembly,
            "SkyCD.Plugin.FileFormat.DiskCatalogMaker.Translations."));
    }

    private static readonly string[] GenericCsvHeaders = ["NodeId", "ParentId", "Kind", "Name", "SizeBytes"];

    public FileFormatDescriptor SupportedFormat =>
        new(
            FormatId: "diskcatalogmaker-text",
            DisplayName: "DiskCatalogMaker Text Export",
            Extensions: [".txt", ".tsv"],
            MimeTypes: ["text/plain", "text/tab-separated-values"],
            CanRead: true,
            CanWrite: false);

    /// <summary>
    /// Inspects the stream content to verify if it represents a DiskCatalogMaker text export.
    /// Preserves the stream position.
    /// </summary>
    /// <remarks>
    /// The export is decoded with the same strict profile resolution the import uses, so an export
    /// is never recognised under one encoding and imported under another. Headers from other catalog
    /// tools (checksums, tags, catalog paths, Disk Explorer structural labels) veto the match so this
    /// plugin does not steal their formats.
    /// </remarks>
    public bool CanHandleContent(Stream stream, string? fileName = null)
    {
        if (!stream.CanRead)
        {
            return false;
        }

        var initialPosition = stream.CanSeek ? stream.Position : -1;
        try
        {
            var data = ReadAllBytes(stream);
            var encoding = LegacyEncodingDetector.Detect(data);
            if (encoding is null)
            {
                return false;
            }

            using var csv = OpenCsv(encoding.Decode(data));
            if (!csv.Read())
            {
                return false;
            }

            var headerFields = ReadFields(csv);
            // Must NOT match SkyCD generic CSV
            if (GenericCsvHeaders.SequenceEqual(headerFields, StringComparer.OrdinalIgnoreCase))
            {
                return false;
            }

            // DiskCatalogMaker fixes the Name attribute as the first list-view column; exports
            // from other tools (Disk Explorer starts with VOLUME, WinCatalog with Disk) fail here.
            if (DiskCatalogMakerProfile.MapColumn(headerFields[0]) != DiskCatalogMakerColumn.Name)
            {
                return false;
            }

            // Headers distinctive to other catalog tools veto the match
            if (headerFields.Any(field => DiskCatalogMakerProfile.IsVetoHeader(field)))
            {
                return false;
            }

            var hasPath = false;
            var hasName = false;
            var supportingColumnsCount = 0;

            foreach (var field in headerFields)
            {
                switch (DiskCatalogMakerProfile.MapColumn(field))
                {
                    case DiskCatalogMakerColumn.Path:
                        hasPath = true;
                        break;
                    case DiskCatalogMakerColumn.Name:
                        hasName = true;
                        break;
                    case DiskCatalogMakerColumn.Size:
                    case DiskCatalogMakerColumn.Kind:
                    case DiskCatalogMakerColumn.DateModified:
                    case DiskCatalogMakerColumn.DateCreated:
                    case DiskCatalogMakerColumn.Creator:
                    case DiskCatalogMakerColumn.TypeCode:
                    case DiskCatalogMakerColumn.Comments:
                    case DiskCatalogMakerColumn.Label:
                    case DiskCatalogMakerColumn.Disk:
                        supportingColumnsCount++;
                        break;
                }
            }

            return hasPath && hasName && supportingColumnsCount >= 1;
        }
        catch
        {
            return false;
        }
        finally
        {
            if (initialPosition >= 0 && stream.CanSeek)
            {
                stream.Position = initialPosition;
            }
        }
    }

    public async Task ReadAsync(string sourcePath, ICatalog catalog, CancellationToken cancellationToken = default)
    {
        var metadata = new Dictionary<string, object?>(StringComparer.Ordinal);
        await catalog.Items.ReplaceAsync(ReadRecordsAsync(sourcePath, metadata, cancellationToken), cancellationToken);
        foreach (var (name, value) in metadata)
        {
            catalog.Properties[name] = value;
        }
    }

    private async IAsyncEnumerable<CatalogItem> ReadRecordsAsync(string sourcePath,
        Dictionary<string, object?> metadata, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var data = await File.ReadAllBytesAsync(sourcePath, cancellationToken);
        var encoding = LegacyEncodingDetector.Detect(data) ?? throw new DiskCatalogMakerUnsupportedEncodingException();

        string text;
        try
        {
            text = encoding.Decode(data);
        }
        catch (DecoderFallbackException)
        {
            throw new DiskCatalogMakerUnsupportedEncodingException();
        }

        using var csv = OpenCsv(text);
        var rows = new List<List<string>>();
        while (await csv.ReadAsync(cancellationToken))
        {
            rows.Add(ReadFields(csv));
        }

        cancellationToken.ThrowIfCancellationRequested();
        if (rows.Count == 0)
        {
            throw new DiskCatalogMakerCorruptHeaderException();
        }

        var document = DiskCatalogMakerHierarchyBuilder.Build(rows, csv.Separator, encoding.DisplayName);

        foreach (var item in DiskCatalogMakerImportItems.Create(document.Records, document.Summary, metadata, cancellationToken))
        {
            yield return item;
        }
    }

    private static CsvReader OpenCsv(string text)
    {
        var normalizedText = text.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n');
        return CsvReader.Create(new StringReader(normalizedText), new CsvReaderOptions
        {
            DetectSeparatorHint = false,
            HasHeader = false,
            SkipEmptyLines = true,
            MalformedData = CsvMalformedDataHandling.Recover,
            AllowLineBreaksInQuotes = true,
            ShouldSkipRecord = static row => row.FieldCount == 1 && string.IsNullOrWhiteSpace(row.GetString(0))
        }, leaveOpen: false);
    }

    private static List<string> ReadFields(CsvReader reader) =>
        Enumerable.Range(0, reader.FieldCount).Select(reader.GetString).ToList();

    private static byte[] ReadAllBytes(Stream stream)
    {
        using var buffer = new MemoryStream();
        stream.CopyTo(buffer);
        return buffer.ToArray();
    }
}
