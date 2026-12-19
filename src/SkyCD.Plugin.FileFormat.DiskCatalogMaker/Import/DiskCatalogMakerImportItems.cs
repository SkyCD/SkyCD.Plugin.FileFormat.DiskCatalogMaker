using System.Collections.Generic;
using SkyCD.SDK.Models;
using System.Text.Json;
using System.Threading;
using SkyCD.SDK.Capabilities.Catalog;

namespace SkyCD.Plugin.FileFormat.DiskCatalogMaker.Import;

internal static class DiskCatalogMakerImportItems
{
    internal const string SummarySection = "diskCatalogMakerImportSummary";

    internal static IEnumerable<CatalogItem> Create<TSummary>(IEnumerable<CatalogItem> records,
        TSummary summary, Dictionary<string, object?> metadata, CancellationToken cancellationToken)
    {
        foreach (var record in records)
        {
            cancellationToken.ThrowIfCancellationRequested();
            yield return record;
        }

        cancellationToken.ThrowIfCancellationRequested();
        metadata[SummarySection] = JsonSerializer.SerializeToElement(summary, JsonSerializerOptions.Web);
    }
}
