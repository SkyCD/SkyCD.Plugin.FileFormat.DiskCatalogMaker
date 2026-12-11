using System;

namespace SkyCD.Plugin.FileFormat.DiskCatalogMaker.Exceptions;

public sealed class DiskCatalogMakerMissingRowPathException() : InvalidOperationException("Row does not specify a Path.");
