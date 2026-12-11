namespace SkyCD.Plugin.FileFormat.DiskCatalogMaker.Exceptions;

public sealed class DiskCatalogMakerV5UnsupportedByteOrderException(object endianMarker, object? source)
    : DiskCatalogMakerV5CorruptCatalogException($"unsupported byte-order marker 0x{endianMarker:X4} at offset 10 in '{source}'; only little-endian v5 catalogs are supported.");
