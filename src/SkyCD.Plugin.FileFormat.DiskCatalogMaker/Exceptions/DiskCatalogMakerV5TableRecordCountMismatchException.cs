namespace SkyCD.Plugin.FileFormat.DiskCatalogMaker.Exceptions;

public sealed class DiskCatalogMakerV5TableRecordCountMismatchException(ulong tableId, object? headerRecordCount, object? recordCount, object? offset)
    : DiskCatalogMakerV5CorruptCatalogException($"table 0x{tableId:X} header record count {headerRecordCount} does not match directory count {recordCount} at offset {offset}.");
