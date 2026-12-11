namespace SkyCD.Plugin.FileFormat.DiskCatalogMaker.Exceptions;

public sealed class DiskCatalogMakerV5TableCountLimitException(object? tableCountRaw, object? maximumTableCount, object? source)
    : DiskCatalogMakerV5CorruptCatalogException($"table count {tableCountRaw} exceeds the supported maximum of {maximumTableCount} ({source}).");
