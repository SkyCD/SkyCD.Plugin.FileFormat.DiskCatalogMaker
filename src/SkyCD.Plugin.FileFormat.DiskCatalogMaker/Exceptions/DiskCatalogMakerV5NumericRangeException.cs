namespace SkyCD.Plugin.FileFormat.DiskCatalogMaker.Exceptions;

public sealed class DiskCatalogMakerV5NumericRangeException(object? context, object? value, object? source)
    : DiskCatalogMakerV5CorruptCatalogException($"{context} {value} exceeds the supported range ({source}).");
