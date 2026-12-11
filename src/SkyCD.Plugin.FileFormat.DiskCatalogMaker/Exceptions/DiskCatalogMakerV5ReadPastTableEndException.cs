namespace SkyCD.Plugin.FileFormat.DiskCatalogMaker.Exceptions;

public sealed class DiskCatalogMakerV5ReadPastTableEndException(object? context, object? position, object? requested, ulong tableId, object? payloadEnd)
    : DiskCatalogMakerV5CorruptCatalogException($"{context} at offset {position} requests {requested} byte(s) but table 0x{tableId:X} ends at offset {payloadEnd}.");
