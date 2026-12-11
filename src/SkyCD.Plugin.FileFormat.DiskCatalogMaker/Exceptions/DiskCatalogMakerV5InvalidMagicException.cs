namespace SkyCD.Plugin.FileFormat.DiskCatalogMaker.Exceptions;

public sealed class DiskCatalogMakerV5InvalidMagicException(object? source)
    : DiskCatalogMakerV5CorruptCatalogException($"invalid magic at offset 0 in '{source}'; expected 'DCM5'.");
