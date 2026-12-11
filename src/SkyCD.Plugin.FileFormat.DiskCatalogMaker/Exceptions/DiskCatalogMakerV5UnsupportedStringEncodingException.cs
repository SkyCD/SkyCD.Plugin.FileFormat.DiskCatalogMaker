namespace SkyCD.Plugin.FileFormat.DiskCatalogMaker.Exceptions;

public sealed class DiskCatalogMakerV5UnsupportedStringEncodingException(object? stringId, ulong tableId, object? encoding)
    : DiskCatalogMakerV5CorruptCatalogException($"string {stringId} in table 0x{tableId:X} uses unsupported encoding tag {encoding}.");
