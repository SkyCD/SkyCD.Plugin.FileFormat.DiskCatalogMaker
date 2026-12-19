using SkyCD.Plugin.FileFormat.DiskCatalogMaker.Exceptions;
using SkyCD.SDK.Models;
using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using SkyCD.SDK.Capabilities.FileFormats;
using SkyCD.TestSupport;
using Xunit;
using SkyCD.Plugin.FileFormat.DiskCatalogMaker.Models;

using SkyCD.SDK.Capabilities.Catalog;
using static SkyCD.Plugin.FileFormat.DiskCatalogMaker.Tests.ReaderFixture;

namespace SkyCD.Plugin.FileFormat.DiskCatalogMaker.Tests;

public sealed class DiskCatalogMakerEncodingTests
{
    private const string Report = "Name\tPath\tSize\tKind\tDate Modified\r\ncaf\u00e9.txt\t/Volumes/Disque/\u00e9t\u00e9/caf\u00e9.txt\t100\tPlain text\t2026-01-01 10:00:00\r\n";

    [Theory]
    [InlineData("utf8", false)]
    [InlineData("utf8", true)]
    [InlineData("le", false)]
    [InlineData("le", true)]
    [InlineData("be", false)]
    [InlineData("be", true)]
    [InlineData("1252", false)]
    public async Task RecognitionAndImport_PreserveUnicodeAndStreamPosition(string kind, bool bom)
    {
        var encoding = kind switch
        {
            "le" => (Encoding)new UnicodeEncoding(false, bom, true),
            "be" => new UnicodeEncoding(true, bom, true),
            "1252" => CodePagesEncodingProvider.Instance.GetEncoding(1252)!,
            _ => new UTF8Encoding(bom, true)
        };
        var data = encoding.GetPreamble().Concat(encoding.GetBytes(Report)).ToArray();
        using var stream = new MemoryStream(new byte[] { 42 }.Concat(data).ToArray());
        stream.Position = 1;
        var plugin = new DiskCatalogMakerPlugin(new RecordingTranslationService());
        Assert.True(plugin.CanHandleContent(stream));
        Assert.Equal(1, stream.Position);
        var document = await ReadTextAsync(data);
        Assert.Contains(document.Records, row => Equals(row.Name, "caf\u00e9.txt"));
        Assert.Contains(document.Records, row => Equals(row.Name, "\u00e9t\u00e9"));
        Assert.DoesNotContain(document.Records, row => row.Name.Contains('\uFFFD') || row.Properties.Values.Any(value => value?.ToString()?.Contains('\uFFFD') == true));
    }

    [Theory]
    [InlineData("diskcatalogmaker-standard-en.txt")]
    [InlineData("diskcatalogmaker-reordered-columns.txt")]
    [InlineData("diskcatalogmaker-localized-de.txt")]
    [InlineData("diskcatalogmaker-hfs-paths.txt")]
    public async Task Fixtures_AreRecognizedAndImported(string name)
    {
        var fixturePath = Path.Combine(AppContext.BaseDirectory, "Fixtures", "DiskCatalogMaker", name);
        using var stream = File.OpenRead(fixturePath);
        var plugin = new DiskCatalogMakerPlugin(new RecordingTranslationService());
        Assert.True(plugin.CanHandleContent(stream));
        var document = await ReadTextAsync(fixturePath);
        Assert.Equal(0, document.Summary.SkippedRecordsCount);
        if (name == "diskcatalogmaker-standard-en.txt")
        {
            var folder = Assert.Single(document.Records, row => Equals(row.Name, "Photos"));
            Assert.Equal(CatalogItemKind.Folder, folder.Kind);
            var file = Assert.Single(document.Records, row => Equals(row.Name, "ski-trip.jpg"));
            Assert.Equal(folder.Id, document.Records.Single(row => Equals(row.Name, "2026")).ParentId);
            Assert.Equal(
                document.Records.Single(row => Equals(row.Name, "2026")).Id,
                file.ParentId);
            var properties = file.Properties;
            Assert.Contains("/Volumes/Archive Disk 1/Photos/2026/ski-trip.jpg", properties["DiskCatalogMakerPath"]?.ToString());
        }
    }

    /// <summary>
    /// A payload whose bytes do not decode under the detected encoding is rejected by recognition and by
    /// the import, so a report is never imported with replacement characters.
    /// </summary>
    [Theory]
    [InlineData(new byte[] { 0xEF, 0xBB, 0xBF, 0xE9 })]
    public async Task UndecodableEncoding_IsRejectedConsistently(byte[] suffix)
    {
        var data = suffix.Concat(Encoding.ASCII.GetBytes(Report)).ToArray();
        using var stream = new MemoryStream(data);
        var plugin = new DiskCatalogMakerPlugin(new RecordingTranslationService());
        Assert.False(plugin.CanHandleContent(stream));
        await Assert.ThrowsAsync<DiskCatalogMakerUnsupportedEncodingException>(() => ReadTextAsync(data));
    }

    /// <summary>
    /// A payload that decodes but does not carry a recognisable report header is rejected as well.
    /// </summary>
    [Theory]
    [InlineData(new byte[] { 0xFF, 0xFE, 0x00, 0x00 })]
    [InlineData(new byte[] { 0xFF, 0xFE, 0x41 })]
    public async Task UnrecognisableHeader_IsRejectedConsistently(byte[] suffix)
    {
        var data = suffix.Concat(Encoding.ASCII.GetBytes(Report)).ToArray();
        using var stream = new MemoryStream(data);
        var plugin = new DiskCatalogMakerPlugin(new RecordingTranslationService());
        Assert.False(plugin.CanHandleContent(stream));
        await Assert.ThrowsAnyAsync<InvalidOperationException>(() => ReadTextAsync(data));
    }

    /// <summary>
    /// Bytes the previous Windows-1252 heuristic refused are now resolved to the code page they belong to,
    /// so the export is decoded instead of failing, and the rows are still recovered. Recognition keeps
    /// rejecting the export, because the mangled first header field is no longer the Name column the
    /// DiskCatalogMaker layout starts with.
    /// </summary>
    [Fact]
    public async Task LegacyCodePageBytes_AreDecodedInsteadOfFailing()
    {
        var data = new byte[] { 0x81, 0xFF }.Concat(Encoding.ASCII.GetBytes(Report)).ToArray();
        using var stream = new MemoryStream(data);
        var plugin = new DiskCatalogMakerPlugin(new RecordingTranslationService());
        Assert.False(plugin.CanHandleContent(stream));
        var document = await ReadTextAsync(data);
        Assert.Equal("ibm850", document.Summary.DetectedEncoding);
        Assert.Equal(3, document.Records.Count);
        Assert.Contains(document.Records, row => Equals(row.Name, "caf?.txt"));
        Assert.DoesNotContain(document.Records, row => row.Name.Contains('\uFFFD') || row.Properties.Values.Any(value => value?.ToString()?.Contains('\uFFFD') == true));
    }

    [Fact]
    public async Task EmptyInput_ReportsActionableEncodingError()
    {

        var failure = await Assert.ThrowsAsync<DiskCatalogMakerUnsupportedEncodingException>(() => ReadTextAsync([]));

        Assert.Contains("UTF-8", failure.Message);
        Assert.Contains("not decoded with a lossy fallback", failure.Message);
    }

    [Theory]
    [MemberData(nameof(LegacyEncodingSamples.Cases), MemberType = typeof(LegacyEncodingSamples))]
    public async Task Import_DetectsAndPreservesLegacyEncodings(
        string encodingName,
        bool includeByteOrderMark,
        string expectedComment)
    {
        var report = $"Name\tPath\tSize\tKind\tComments\r\nfile.txt\t/Volumes/Archive/file.txt\t100\tPlain text\t{expectedComment}\r\n";
        var data = LegacyEncodingSamples.Encode(encodingName, includeByteOrderMark, report);
        using var stream = new MemoryStream(data);
        var plugin = new DiskCatalogMakerPlugin(new RecordingTranslationService());

        Assert.True(plugin.CanHandleContent(stream));
        var document = await ReadTextAsync(data);
        var file = Assert.Single(document.Records, row => Equals(row.Name, "file.txt"));
        var properties = file.Properties;
        Assert.Equal(expectedComment, properties["Comments"]);
    }
}
