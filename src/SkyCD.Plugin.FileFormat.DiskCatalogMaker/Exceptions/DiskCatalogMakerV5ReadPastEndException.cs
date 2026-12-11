namespace SkyCD.Plugin.FileFormat.DiskCatalogMaker.Exceptions;

public sealed class DiskCatalogMakerV5ReadPastEndException(object? context, object? offset, object? count, object? sourceDescription, object? length)
    : DiskCatalogMakerV5CorruptCatalogException($"{context} at offset {offset} requests {count} byte(s), but '{sourceDescription}' is only {length} byte(s) long.");
