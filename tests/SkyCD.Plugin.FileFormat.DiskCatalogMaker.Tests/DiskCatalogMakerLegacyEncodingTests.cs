using SkyCD.Plugin.FileFormat.DiskCatalogMaker.Exceptions;
using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using SkyCD.Plugin.FileFormat.DiskCatalogMaker;
using SkyCD.Plugin.FileFormat.DiskCatalogMaker.Models;
using SkyCD.SDK.Capabilities.FileFormats;
using Xunit;

using SkyCD.SDK.Capabilities.Catalog;
using static SkyCD.Plugin.FileFormat.DiskCatalogMaker.Tests.ReaderFixture;

namespace SkyCD.Plugin.FileFormat.DiskCatalogMaker.Tests;

/// <summary>
/// Covers the character encoding detection the DiskCatalogMaker importer resolves through UTF.Unknown.
/// </summary>
public sealed class DiskCatalogMakerLegacyEncodingTests
{
    private const string Header = "Name\tPath\tSize\tKind\tDate Modified\n";

    [Theory]
    [InlineData("utf8", false, "UTF-8")]
    [InlineData("utf8", true, "UTF-8 with BOM")]
    [InlineData("utf16le", false, "UTF-16 LE")]
    [InlineData("utf16le", true, "UTF-16 LE")]
    [InlineData("utf16be", false, "UTF-16 BE")]
    [InlineData("utf16be", true, "UTF-16 BE")]
    [InlineData("cp1252", false, "Windows-1252 (ANSI)")]
    [InlineData("cp1251", false, "Windows-1251")]
    [InlineData("shift-jis", false, "Shift-JIS")]
    [InlineData("gb18030", false, "GB18030")]
    public async Task LegacyCodePages_AreDetectedAndImported(string kind, bool byteOrderMark, string expectedEncoding)
    {
        var (name, comment) = SampleFor(kind);
        var encoding = EncodingFor(kind, byteOrderMark);
        var payload = encoding.GetPreamble().Concat(encoding.GetBytes(BuildReport(name, comment))).ToArray();
        using var stream = new MemoryStream(payload);
        var plugin = new DiskCatalogMakerPlugin(new RecordingTranslationRegistry());

        Assert.True(plugin.CanHandleContent(stream));

        var document = await ReadTextAsync(payload);

        Assert.Equal(expectedEncoding, document.Summary.DetectedEncoding);
        Assert.Contains(document.Records, row => Equals(row.Name, name));
        Assert.DoesNotContain(document.Records, row => row.Name.Contains('\uFFFD') || row.Properties.Values.Any(value => value?.ToString()?.Contains('\uFFFD') == true));
    }

    [Fact]
    public async Task UndetectableEncoding_ProducesActionableImportError()
    {
        using var stream = new MemoryStream([]);
        var plugin = new DiskCatalogMakerPlugin(new RecordingTranslationRegistry());

        Assert.False(plugin.CanHandleContent(stream));

        var failure = await Assert.ThrowsAsync<DiskCatalogMakerUnsupportedEncodingException>(() => ReadTextAsync([]));

        Assert.Contains("UTF-8", failure.Message);
        Assert.Contains("not decoded with a lossy fallback", failure.Message);
    }

    private static string BuildReport(string name, string comment) =>
        $"{Header}{name}\t/Volumes/Archive/{name}\t1024\tPlain text\t2026-01-01 10:00:00\t{comment}\n";

    private static (string Name, string Comment) SampleFor(string kind) => kind switch
    {
        "cp1251" => ("Первый сериал", "Тоже видел"),
        "shift-jis" => ("第一シリーズ", "見た"),
        "gb18030" => ("第一部", "看过了"),
        _ => ("café.txt", "déjà vu")
    };

    private static Encoding EncodingFor(string kind, bool byteOrderMark) => kind switch
    {
        "utf8" => new UTF8Encoding(byteOrderMark, true),
        "utf16le" => new UnicodeEncoding(false, byteOrderMark, true),
        "utf16be" => new UnicodeEncoding(true, byteOrderMark, true),
        "cp1252" => CodePagesEncodingProvider.Instance.GetEncoding(1252)!,
        "cp1251" => CodePagesEncodingProvider.Instance.GetEncoding(1251)!,
        "shift-jis" => CodePagesEncodingProvider.Instance.GetEncoding(932)!,
        "gb18030" => CodePagesEncodingProvider.Instance.GetEncoding(54936)!,
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "Unsupported encoding kind.")
    };
}
