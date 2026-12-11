namespace SkyCD.Plugin.FileFormat.DiskCatalogMaker.Exceptions;

public sealed class DiskCatalogMakerV5TrailingTableDataException(object? tableName, ulong tableId, object? byteCount)
    : DiskCatalogMakerV5CorruptCatalogException($"{tableName} 0x{tableId:X} contains {byteCount} trailing byte(s) after its declared records.");
