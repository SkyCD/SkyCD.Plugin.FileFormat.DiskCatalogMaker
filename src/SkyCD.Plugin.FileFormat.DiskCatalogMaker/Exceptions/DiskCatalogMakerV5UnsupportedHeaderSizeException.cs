namespace SkyCD.Plugin.FileFormat.DiskCatalogMaker.Exceptions;

public sealed class DiskCatalogMakerV5UnsupportedHeaderSizeException(object? headerSize, object? source, object? headerSize3)
    : DiskCatalogMakerV5CorruptCatalogException($"unsupported header size {headerSize} at offset 4 in '{source}'; expected {headerSize3}.");
