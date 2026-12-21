using System.Collections.Generic;
using SkyCD.SDK.Database.Catalog.Items;


namespace SkyCD.Plugin.FileFormat.DiskCatalogMaker.Models;

/// <summary>Reconstructed catalog records and the import execution summary.</summary>
public sealed record DiskCatalogMakerReportDocument(
    IReadOnlyList<CatalogItem> Records, DiskCatalogMakerImportSummary Summary);
