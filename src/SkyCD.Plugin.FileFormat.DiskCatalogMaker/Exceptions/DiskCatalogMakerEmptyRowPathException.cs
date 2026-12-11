using System;

namespace SkyCD.Plugin.FileFormat.DiskCatalogMaker.Exceptions;

public sealed class DiskCatalogMakerEmptyRowPathException() : InvalidOperationException("Row Path contains no usable segments.");
