using System.Collections.Generic;
using SkyCD.SDK.Models;
using SkyCD.SDK.Capabilities.Catalog;

namespace SkyCD.Plugin.FileFormat.DiskCatalogMaker.Models;

/// <summary>Reconstructed catalog records and the import execution summary.</summary>
public sealed record DiskCatalogMakerV5ReportDocument(
    IReadOnlyList<CatalogItem> Records, DiskCatalogMakerV5ImportSummary Summary);
