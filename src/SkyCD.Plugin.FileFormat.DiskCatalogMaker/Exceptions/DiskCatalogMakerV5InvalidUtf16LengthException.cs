namespace SkyCD.Plugin.FileFormat.DiskCatalogMaker.Exceptions;

public sealed class DiskCatalogMakerV5InvalidUtf16LengthException(object? stringId, ulong tableId, object? length)
    : DiskCatalogMakerV5CorruptCatalogException($"string {stringId} in table 0x{tableId:X} has an odd byte length {length} for UTF-16.");
