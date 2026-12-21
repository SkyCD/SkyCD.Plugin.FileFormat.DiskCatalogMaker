using SkyCD.Plugin.FileFormat.DiskCatalogMaker.Exceptions;
using SkyCD.SDK.Database.Catalog;
using SkyCD.SDK.Database.Catalog.Items;
using SkyCD.Plugin.FileFormat.DiskCatalogMaker.Import;
using SkyCD.Plugin.FileFormat.DiskCatalogMaker.Models;
using SkyCD.Plugin.FileFormat.DiskCatalogMaker.Parsing;

using SkyCD.SDK.FileFormats;
using SkyCD.SDK.FileFormats.Detection;
using SkyCD.SDK.FileFormats.Reading;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using System.Threading;
using System;

namespace SkyCD.Plugin.FileFormat.DiskCatalogMaker;

/// <summary>
/// Read-only file format plugin for native DiskCatalogMaker v5 catalogs
/// (.dcmf single-file catalogs and .dcmd package catalogs).
/// </summary>
public sealed class DiskCatalogMakerV5Plugin :
    IFileReaderCapability,
    IContentAwareFileFormatCapability,
    IFolderAwareFileFormatCapability
{
    public FileFormatDescriptor SupportedFormat =>
        new(
            FormatId: "diskcatalogmaker-v5",
            DisplayName: "DiskCatalogMaker Catalog v5 (*.dcmf, *.dcmd)",
            Extensions: [".dcmf", ".dcmd"],
            MimeTypes: ["application/x-disccatalogmaker-catalog", "application/x-disccatalogmaker-catalog-package"],
            CanRead: true,
            CanWrite: false,
            SupportsFolder: true);

    /// <summary>
    /// Recognises the v5 binary header by structure, not by file extension.
    /// Preserves the stream position.
    /// </summary>
    public bool CanHandleContent(Stream stream, string? fileName = null)
    {
        if (stream is null || !stream.CanRead || !stream.CanSeek)
        {
            return false;
        }

        var initialPosition = stream.Position;
        try
        {
            Span<byte> header = stackalloc byte[DiskCatalogMakerV5Format.HeaderSize];
            return ReadHeader(stream, header) && LooksLikeCatalogHeader(header);
        }
        catch
        {
            return false;
        }
        finally
        {
            stream.Position = initialPosition;
        }
    }

    /// <summary>
    /// Recognises a .dcmd package by requiring a structurally valid Catalog.dcm payload.
    /// </summary>
    public bool CanHandleFolder(string folderPath)
    {
        if (string.IsNullOrWhiteSpace(folderPath) || !Directory.Exists(folderPath))
        {
            return false;
        }

        try
        {
            var catalogPath = Path.Combine(folderPath, "Catalog.dcm");
            if (!File.Exists(catalogPath))
            {
                return false;
            }

            using var stream = new FileStream(
                catalogPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite, 64, FileOptions.SequentialScan);
            Span<byte> header = stackalloc byte[DiskCatalogMakerV5Format.HeaderSize];
            return ReadHeader(stream, header) && LooksLikeCatalogHeader(header);
        }
        catch
        {
            return false;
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
        var catalogPath = sourcePath;
        string? packageRoot = null;

        if (Directory.Exists(sourcePath))
        {
            packageRoot = sourcePath;
            catalogPath = Path.Combine(sourcePath, "Catalog.dcm");
            if (!File.Exists(catalogPath))
            {
                throw new DiskCatalogMakerV5MissingCatalogException(sourcePath);
            }
        }
        else if (string.Equals(Path.GetFileName(sourcePath), "Catalog.dcm", StringComparison.OrdinalIgnoreCase))
        {
            packageRoot = Path.GetDirectoryName(Path.GetFullPath(sourcePath));
        }

        var payload = await ReadFileBoundedAsync(catalogPath, cancellationToken);

        cancellationToken.ThrowIfCancellationRequested();

        var catalog = DiskCatalogMakerV5Parser.Parse(payload, catalogPath);

        cancellationToken.ThrowIfCancellationRequested();

        var document = DiskCatalogMakerV5HierarchyBuilder.Build(catalog, packageRoot);

        foreach (var item in DiskCatalogMakerImportItems.Create(document.Records, document.Summary, metadata, cancellationToken))
        {
            yield return item;
        }
    }

    private static bool ReadHeader(Stream stream, Span<byte> header)
    {
        var total = 0;
        while (total < header.Length)
        {
            var read = stream.Read(header[total..]);
            if (read == 0)
            {
                return false;
            }

            total += read;
        }

        return true;
    }

    private static bool LooksLikeCatalogHeader(ReadOnlySpan<byte> header)
    {
        if (header.Length < DiskCatalogMakerV5Format.HeaderSize)
        {
            return false;
        }

        if (!header[..DiskCatalogMakerV5Format.Magic.Length].SequenceEqual(DiskCatalogMakerV5Format.Magic))
        {
            return false;
        }

        var headerSize = (ushort)(header[4] | (header[5] << 8));
        var endianMarker = (ushort)(header[10] | (header[11] << 8));
        return headerSize == DiskCatalogMakerV5Format.HeaderSize &&
               endianMarker == DiskCatalogMakerV5Format.LittleEndianMarker;
    }

    private static async Task<byte[]> ReadFileBoundedAsync(string path, CancellationToken cancellationToken)
    {
        await using var stream = new FileStream(
            path, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, FileOptions.Asynchronous | FileOptions.SequentialScan);
        if (stream.Length > DiskCatalogMakerV5Format.MaximumCatalogBytes)
        {
            throw new DiskCatalogMakerV5CatalogTooLargeException(
                stream.Length, DiskCatalogMakerV5Format.MaximumCatalogBytes);
        }

        using var buffer = new MemoryStream();
        var chunk = new byte[81920];
        long total = 0;
        while (true)
        {
            var read = await stream.ReadAsync(chunk.AsMemory(), cancellationToken);
            if (read == 0)
            {
                break;
            }

            total += read;
            if (total > DiskCatalogMakerV5Format.MaximumCatalogBytes)
            {
                throw new DiskCatalogMakerV5CatalogTooLargeException(
                    total, DiskCatalogMakerV5Format.MaximumCatalogBytes);
            }

            await buffer.WriteAsync(chunk.AsMemory(0, read), cancellationToken);
        }

        return buffer.ToArray();
    }
}
