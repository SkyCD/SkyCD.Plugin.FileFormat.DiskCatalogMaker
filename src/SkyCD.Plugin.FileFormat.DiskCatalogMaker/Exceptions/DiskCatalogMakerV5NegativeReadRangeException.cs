namespace SkyCD.Plugin.FileFormat.DiskCatalogMaker.Exceptions;

public sealed class DiskCatalogMakerV5NegativeReadRangeException(object? context, object? offset, object? count, object? sourceDescription)
    : DiskCatalogMakerV5CorruptCatalogException($"{context} requested a negative offset or length (offset {offset}, length {count}) in '{sourceDescription}'.");
