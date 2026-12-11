namespace SkyCD.Plugin.FileFormat.DiskCatalogMaker.Exceptions;

public sealed class DiskCatalogMakerV5DuplicateTableIdException(ulong tableId, object? source)
    : DiskCatalogMakerV5CorruptCatalogException($"table identifier 0x{tableId:X} appears more than once in the table directory ({source}).");
