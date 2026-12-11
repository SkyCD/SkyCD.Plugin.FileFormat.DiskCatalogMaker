namespace SkyCD.Plugin.FileFormat.DiskCatalogMaker.Exceptions;

public sealed class DiskCatalogMakerV5TableRecordCountLimitException(ulong tableId, object? recordCount, object? maximumRecordCount, object? source)
    : DiskCatalogMakerV5CorruptCatalogException($"table 0x{tableId:X} declares {recordCount} records, exceeding the supported maximum of {maximumRecordCount} ({source}).");
