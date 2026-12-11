namespace SkyCD.Plugin.FileFormat.DiskCatalogMaker.Exceptions;

public sealed class DiskCatalogMakerV5DuplicateVolumeIdException(object? volumeId, ulong tableId)
    : DiskCatalogMakerV5CorruptCatalogException($"volume identifier {volumeId} appears more than once in table 0x{tableId:X}.");
