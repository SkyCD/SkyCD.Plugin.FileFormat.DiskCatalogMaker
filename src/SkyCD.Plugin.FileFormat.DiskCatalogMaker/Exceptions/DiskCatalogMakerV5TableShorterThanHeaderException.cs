namespace SkyCD.Plugin.FileFormat.DiskCatalogMaker.Exceptions;

public sealed class DiskCatalogMakerV5TableShorterThanHeaderException(ulong tableId, object? length, object? tableHeaderSize, object? source)
    : DiskCatalogMakerV5CorruptCatalogException($"table 0x{tableId:X} declares a length of {length} byte(s), shorter than its {tableHeaderSize}-byte header ({source}).");
