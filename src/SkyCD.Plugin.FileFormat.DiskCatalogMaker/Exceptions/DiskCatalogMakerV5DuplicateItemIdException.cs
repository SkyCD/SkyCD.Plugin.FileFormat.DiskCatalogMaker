namespace SkyCD.Plugin.FileFormat.DiskCatalogMaker.Exceptions;

public sealed class DiskCatalogMakerV5DuplicateItemIdException(object? itemId, object? volumeId, ulong tableId)
    : DiskCatalogMakerV5CorruptCatalogException($"item identifier {itemId} in volume {volumeId} appears more than once in table 0x{tableId:X}.");
