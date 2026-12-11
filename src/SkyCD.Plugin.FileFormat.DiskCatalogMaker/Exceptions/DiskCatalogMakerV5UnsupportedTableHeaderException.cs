namespace SkyCD.Plugin.FileFormat.DiskCatalogMaker.Exceptions;

public sealed class DiskCatalogMakerV5UnsupportedTableHeaderException(ulong tableId, object? headerValue, object? offset, object? length)
    : DiskCatalogMakerV5CorruptCatalogException($"table 0x{tableId:X} has unsupported header value {headerValue} (offset {offset}, size {length}).");
