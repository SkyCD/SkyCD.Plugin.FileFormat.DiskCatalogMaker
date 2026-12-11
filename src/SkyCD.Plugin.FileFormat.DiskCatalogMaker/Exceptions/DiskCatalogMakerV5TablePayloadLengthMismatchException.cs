namespace SkyCD.Plugin.FileFormat.DiskCatalogMaker.Exceptions;

public sealed class DiskCatalogMakerV5TablePayloadLengthMismatchException(ulong tableId, object? payloadLength, object? expectedPayloadLength, object? offset, object? headerValue)
    : DiskCatalogMakerV5CorruptCatalogException($"table 0x{tableId:X} declares payload length {payloadLength} but its directory entry implies {expectedPayloadLength} (offset {offset}, header value {headerValue}).");
