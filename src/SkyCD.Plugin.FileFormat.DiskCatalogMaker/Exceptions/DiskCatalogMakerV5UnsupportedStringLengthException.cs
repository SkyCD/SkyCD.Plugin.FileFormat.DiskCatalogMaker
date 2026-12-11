namespace SkyCD.Plugin.FileFormat.DiskCatalogMaker.Exceptions;

public sealed class DiskCatalogMakerV5UnsupportedStringLengthException(object? index, ulong tableId, object? byteLengthRaw)
    : DiskCatalogMakerV5CorruptCatalogException($"string record {index} in table 0x{tableId:X} declares an unsupported byte length of {byteLengthRaw}.");
