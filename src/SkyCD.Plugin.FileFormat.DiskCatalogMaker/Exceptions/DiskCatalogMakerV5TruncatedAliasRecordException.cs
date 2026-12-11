namespace SkyCD.Plugin.FileFormat.DiskCatalogMaker.Exceptions;

public sealed class DiskCatalogMakerV5TruncatedAliasRecordException(object? index, ulong tableId)
    : DiskCatalogMakerV5CorruptCatalogException($"alias record {index} in table 0x{tableId:X} does not fit within the table.");
