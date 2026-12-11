using System;

namespace SkyCD.Plugin.FileFormat.DiskCatalogMaker.Exceptions;

/// <summary>
/// Thrown when a DiskCatalogMaker v5 catalog violates the documented container or table layout.
/// </summary>
public abstract class DiskCatalogMakerV5CorruptCatalogException(string detail)
    : InvalidOperationException($"DiskCatalogMaker v5 catalog is corrupt: {detail}");
