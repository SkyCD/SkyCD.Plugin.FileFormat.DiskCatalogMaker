namespace SkyCD.Plugin.FileFormat.DiskCatalogMaker.Exceptions;

public sealed class DiskCatalogMakerV5TruncatedHeaderException(object? length, object? headerSize, object? source)
    : DiskCatalogMakerV5CorruptCatalogException($"the payload is {length} byte(s), shorter than the {headerSize}-byte v5 header ({source}).");
