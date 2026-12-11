namespace SkyCD.Plugin.FileFormat.DiskCatalogMaker.Exceptions;

public sealed class DiskCatalogMakerV5InvalidStringEncodingException(object? stringId, ulong tableId, object? encodingName, object? detail)
    : DiskCatalogMakerV5CorruptCatalogException($"string {stringId} in table 0x{tableId:X} is not valid {encodingName}: {detail}");
