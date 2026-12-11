namespace SkyCD.Plugin.FileFormat.DiskCatalogMaker.Exceptions;

public sealed class DiskCatalogMakerV5RecordPayloadSizeMismatchException(ulong tableId, object? recordCount, object? recordSize, object? expected, object? actual)
    : DiskCatalogMakerV5CorruptCatalogException($"table 0x{tableId:X} declares {recordCount} record(s) of {recordSize} byte(s) ({expected} bytes) but its payload is {actual} byte(s).");
