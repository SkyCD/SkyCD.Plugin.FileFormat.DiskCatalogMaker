namespace SkyCD.Plugin.FileFormat.DiskCatalogMaker.Exceptions;

public sealed class DiskCatalogMakerV5DirectoryOverlapsHeaderException(object? directoryOffset, object? source)
    : DiskCatalogMakerV5CorruptCatalogException($"table directory offset {directoryOffset} points inside the catalog header ({source}).");
