namespace SkyCD.Plugin.FileFormat.DiskCatalogMaker.Exceptions;

public sealed class DiskCatalogMakerV5OverlappingTablesException(object? label, object? label2)
    : DiskCatalogMakerV5CorruptCatalogException($"{label} and {label2} overlap; table ranges must not overlap.");
