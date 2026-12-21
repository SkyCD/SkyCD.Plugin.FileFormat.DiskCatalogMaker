using SkyCD.Plugin.FileFormat.DiskCatalogMaker.Exceptions;
using SkyCD.SDK.Database.Catalog.Items;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using SkyCD.SDK.FileFormats.Reading;
using SkyCD.SDK.FileFormats.Writing;
using SkyCD.Plugin.FileFormat.DiskCatalogMaker;
using SkyCD.TestSupport;
using Xunit;
using SkyCD.Plugin.FileFormat.DiskCatalogMaker.Models;


using static SkyCD.Plugin.FileFormat.DiskCatalogMaker.Tests.ReaderFixture;

namespace SkyCD.Plugin.FileFormat.DiskCatalogMaker.Tests;

public sealed class DiskCatalogMakerV5PluginTests
{
    private readonly DiskCatalogMakerV5Plugin plugin = new();

    [Fact]
    public async Task ReadAsync_FromPath_ReconstructsRecordsAndSummary()
    {
        using var workspace = new TestWorkspace();
        workspace.CreateFile("catalog.dcmf", BuildCatalog());
        var document = await ReadV5Async(workspace.GetPath("catalog.dcmf"));

        Assert.Equal(3, document.Records.Count);
        Assert.Null(document.Summary.PackageRoot);
    }

    [Fact]
    public async Task ReadAsync_PackageDirectory_ResolvesThumbnailObjects()
    {
        using var workspace = new TestWorkspace();
        var root = workspace.Root;
        WritePackage(workspace, withCatalog: true, withThumbnail: true);

        var document = await ReadV5Async(root);

        Assert.Equal(root, document.Summary.PackageRoot);
        var properties = Properties(Find(document, "item:1:3"));
        Assert.Equal("Thumbnails/0a/0b/0c/0d.png", properties["Thumbnail"]);
        Assert.Equal("true", properties["ThumbnailResolved"]);
    }

    [Fact]
    public async Task ReadAsync_PackageWithoutThumbnailObject_ReportsUnresolvedButSucceeds()
    {
        using var workspace = new TestWorkspace();
        var root = workspace.Root;
        WritePackage(workspace, withCatalog: true, withThumbnail: false);

        var document = await ReadV5Async(root);

        Assert.Equal("false", Properties(Find(document, "item:1:3"))["ThumbnailResolved"]);
    }

    [Fact]
    public async Task ReadAsync_CatalogDcmFile_UsesParentDirectoryAsPackageRoot()
    {
        using var workspace = new TestWorkspace();
        var root = workspace.Root;
        WritePackage(workspace, withCatalog: true, withThumbnail: true);
        var catalogPath = Path.Combine(root, "Catalog.dcm");

        var document = await ReadV5Async(catalogPath);

        Assert.Equal(root, document.Summary.PackageRoot);
        Assert.Equal("true", Properties(Find(document, "item:1:3"))["ThumbnailResolved"]);
    }

    [Fact]
    public async Task ReadAsync_PackageWithoutCatalog_ReturnsFailure()
    {
        using var workspace = new TestWorkspace();
        var root = workspace.Root;

        var failure = await Assert.ThrowsAsync<DiskCatalogMakerV5MissingCatalogException>(() => ReadV5Async(root));

        Assert.Contains("Catalog.dcm", failure.Message, StringComparison.Ordinal);
        Assert.Contains(root, failure.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ReadAsync_CorruptCatalog_ReturnsFailureWithDiagnostic()
    {
        using var workspace = new TestWorkspace();
        var root = workspace.Root;
        workspace.CreateFile("Catalog.dcm", [1, 2, 3, 4]);

        var failure = await Assert.ThrowsAsync<DiskCatalogMakerV5TruncatedHeaderException>(() => ReadV5Async(root));

        Assert.Contains("shorter than", failure.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ReadAsync_EmptyFile_ThrowsCorruptCatalog()
    {
        using var workspace = new TestWorkspace();
        workspace.CreateFile("catalog.dcmf", []);
        var failure = await Assert.ThrowsAsync<DiskCatalogMakerV5TruncatedHeaderException>(() => ReadV5Async(workspace.GetPath("catalog.dcmf")));

        Assert.Contains("shorter than", failure.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ReadAsync_Cancellation_Propagates()
    {
        var canceled = new CancellationToken(canceled: true);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => ReadV5Async("catalog.dcmf", cancellationToken: canceled));
    }

    [Fact]
    public void Capability_OnlyProvidesReaderRole()
    {
        IFileReaderCapability reader = plugin;
        Assert.False(reader is IFileWriterCapability);
    }

    private static byte[] BuildCatalog()
    {
        var builder = new DiskCatalogMakerV5FixtureBuilder();
        builder.AddVolume(1, "Disk");
        builder.AddItem(1, 2, null, "Photos", DiskCatalogMakerV5ItemKind.Directory);
        builder.AddItem(1, 3, 2, "pic.jpg", thumbnailKey: 0x0A0B0C0D);
        builder.AddThumbnail(0x0A0B0C0D, 3, "png");
        return builder.Build();
    }

    private static void WritePackage(TestWorkspace workspace, bool withCatalog, bool withThumbnail)
    {
        if (withCatalog)
        {
            workspace.CreateFile("Catalog.dcm", BuildCatalog());
        }

        if (withThumbnail)
        {
            workspace.CreateFile("Thumbnails/0a/0b/0c/0d.png", [1, 2, 3]);
        }
    }

    private static CatalogItem Find(DiskCatalogMakerV5ReportDocument document, string nodeId)
    {
        return Assert.Single(document.Records, row => row.Id == nodeId);
    }

    private static IReadOnlyDictionary<string, object?> Properties(CatalogItem row)
    {
        return row.Properties;
    }

}
