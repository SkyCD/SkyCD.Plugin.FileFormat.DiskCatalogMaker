using System.Collections.Generic;
using System.Text.Json;
using System.Threading;
using SkyCD.SDK.Capabilities.Catalog;

namespace SkyCD.Plugin.FileFormat.DiskCatalogMaker.Import;

internal static class DiskCatalogMakerImportItems
{
    internal const string SummarySection = "diskCatalogMakerImportSummary";

    internal static IEnumerable<CatalogRecord> Create<TSummary>(IEnumerable<CatalogRecord> records,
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
