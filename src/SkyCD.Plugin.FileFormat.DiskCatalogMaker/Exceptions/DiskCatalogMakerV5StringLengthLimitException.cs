namespace SkyCD.Plugin.FileFormat.DiskCatalogMaker.Exceptions;

public sealed class DiskCatalogMakerV5StringLengthLimitException(object? index, ulong tableId, object? byteLength, object? maximumStringBytes)
    : DiskCatalogMakerV5CorruptCatalogException($"string record {index} in table 0x{tableId:X} is {byteLength} byte(s), exceeding the supported maximum of {maximumStringBytes}.");
