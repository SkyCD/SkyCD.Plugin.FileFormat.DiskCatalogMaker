namespace SkyCD.Plugin.FileFormat.DiskCatalogMaker.Exceptions;

public sealed class DiskCatalogMakerV5TableIdMismatchException(ulong headerTableId, ulong tableId, object? offset)
    : DiskCatalogMakerV5CorruptCatalogException($"table header identifier 0x{headerTableId:X} does not match directory identifier 0x{tableId:X} at offset {offset}.");
