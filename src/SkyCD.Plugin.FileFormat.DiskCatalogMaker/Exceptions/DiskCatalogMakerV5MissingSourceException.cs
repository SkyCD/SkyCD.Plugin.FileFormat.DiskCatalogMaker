namespace SkyCD.Plugin.FileFormat.DiskCatalogMaker.Exceptions;

public sealed class DiskCatalogMakerV5MissingSourceException()
    : DiskCatalogMakerV5CorruptCatalogException("no catalog source was supplied.");
