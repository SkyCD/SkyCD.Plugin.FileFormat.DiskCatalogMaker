using SkyCD.Testing;
using SkyCD.Plugin.FileFormat.DiskCatalogMaker.Models;
using SkyCD.SDK.Capabilities.Catalog;
using SkyCD.SDK.Capabilities.FileFormats;
using SkyCD.TestSupport;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using System.Threading;
using System;
using Xunit;

namespace SkyCD.Plugin.FileFormat.DiskCatalogMaker.Tests;

internal static class ReaderFixture
{
    internal static async Task<DiskCatalogMakerReportDocument> ReadTextAsync(string path,
        CancellationToken cancellationToken = default)
    {
        using var catalog = new InMemoryCatalogRepository();
        await new DiskCatalogMakerPlugin(new RecordingTranslationService()).ReadAsync(path, catalog, cancellationToken);
        var records = catalog.Items.GetAll();
        var metadata = catalog.Properties;
        var items = await records.ToArrayAsync(cancellationToken);
        return new DiskCatalogMakerReportDocument(items, ReadSummary<DiskCatalogMakerImportSummary>(metadata));
    }

    internal static async Task<DiskCatalogMakerReportDocument> ReadTextAsync(byte[] bytes)
    {
        using var workspace = new TestWorkspace();
        workspace.CreateFile("report.txt", bytes);
        return await ReadTextAsync(workspace.GetPath("report.txt"));
    }

    internal static async Task<DiskCatalogMakerV5ReportDocument> ReadV5Async(string path,
        CancellationToken cancellationToken = default)
    {
        using var catalog = new InMemoryCatalogRepository();
        await new DiskCatalogMakerV5Plugin().ReadAsync(path, catalog, cancellationToken);
        var records = catalog.Items.GetAll();
        var metadata = catalog.Properties;
        var items = await records.ToArrayAsync(cancellationToken);
        return new DiskCatalogMakerV5ReportDocument(items, ReadSummary<DiskCatalogMakerV5ImportSummary>(metadata));
    }

    private static T ReadSummary<T>(IReadOnlyDictionary<string, object?> metadata)
    {
        var summary = Assert.Single(metadata);
        Assert.Equal("diskCatalogMakerImportSummary", summary.Key);
        return Assert.IsType<JsonElement>(summary.Value).Deserialize<T>(JsonSerializerOptions.Web)!;
    }
}
