using SkyCD.TestSupport;
using SkyCD.Plugin.FileFormat.DiskCatalogMaker.Exceptions;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using SkyCD.SDK.Capabilities.FileFormats;
using Xunit;
using SkyCD.Plugin.FileFormat.DiskCatalogMaker.Import;
using SkyCD.Plugin.FileFormat.DiskCatalogMaker.Models;

using SkyCD.SDK.Capabilities.Catalog;
using static SkyCD.Plugin.FileFormat.DiskCatalogMaker.Tests.ReaderFixture;

namespace SkyCD.Plugin.FileFormat.DiskCatalogMaker.Tests;

public sealed class DiskCatalogMakerHierarchyTests
{
    private readonly DiskCatalogMakerPlugin plugin = new(new RecordingTranslationRegistry());

    [Fact]
    public async Task ReadAsync_WithPipeDelimitedExport_DetectsAndImports()
    {
        const string text = "Name|Path|Size|Comments\r\n"
            + "note.txt|Disk:Docs:note.txt|1024|\"First | line\r\nSecond line\"\r\n";
        var bytes = System.Text.Encoding.UTF8.GetBytes(text);
        using var stream = new MemoryStream(bytes);

        Assert.True(plugin.CanHandleContent(stream));
        var document = await ReadTextAsync(bytes);

        Assert.Equal('|', document.Summary.DetectedDelimiter);
        var row = Assert.Single(document.Records, entry => Equals(entry.Name, "note.txt"));
        var properties = row.Properties;
        Assert.Equal("First | line\nSecond line", properties["Comments"]);
    }

    [Theory]
    [InlineData("Library/", "Library/x.txt", "LIbrary/", "LIbrary/x.txt", "root.txt")]
    [InlineData(":Library:", ":Library:x.txt", ":LIbrary:", ":LIbrary:x.txt", ":root.txt")]
    public async Task ReadAsync_RelativePathsPreserveRootItems(string firstFolder, string firstFile,
        string secondFolder, string secondFile, string rootFile)
    {
        var text = "Name|Path|Size|Kind\n" +
            $"Library|{firstFolder}||Folder\n" +
            $"x.txt|{firstFile}|1|File\n" +
            $"LIbrary|{secondFolder}||Folder\n" +
            $"x.txt|{secondFile}|2|File\n" +
            $"root.txt|{rootFile}|3|File\n";
        var document = await ReadTextAsync(Encoding.UTF8.GetBytes(text));
        Assert.Equal(5, document.Records.Count);
        var first = Assert.Single(document.Records, entry => entry.Name == "Library");
        var second = Assert.Single(document.Records, entry => entry.Name == "LIbrary");
        Assert.Null(first.ParentId);
        Assert.Null(second.ParentId);
        Assert.Contains(document.Records, entry => entry.Name == "x.txt" && entry.ParentId == first.Id);
        Assert.Contains(document.Records, entry => entry.Name == "x.txt" && entry.ParentId == second.Id);
        Assert.Contains(document.Records, entry => entry.Name == "root.txt" && entry.ParentId is null);
        Assert.DoesNotContain(document.Records, entry => entry.Kind == CatalogRecordKind.Media);
    }

    [Fact]
    public async Task ReadAsync_MultipleDisksAndDuplicateFilenames_PreservedDistinctly()
    {
        var fixturePath = Path.Combine(AppContext.BaseDirectory, "Fixtures", "DiskCatalogMaker", "diskcatalogmaker-standard-en.txt");

        var doc = await ReadTextAsync(fixturePath);

        // Verify media roots
        var mediaNodes = doc.Records.Where(r => r.Kind == CatalogRecordKind.Media).ToList();
        Assert.Equal(2, mediaNodes.Count);
        Assert.Contains(mediaNodes, m => string.Equals(m.Name, "Archive Disk 1", StringComparison.Ordinal));
        Assert.Contains(mediaNodes, m => string.Equals(m.Name, "Backup 2026", StringComparison.Ordinal));

        // Fully explicit folder rows: nothing synthesized, nothing skipped
        Assert.False(doc.Summary.IsPartialReport);
        Assert.Equal(12, doc.Summary.TotalRecordsRead);
        Assert.Equal(12, doc.Summary.ImportedRecordsCount);
        Assert.Equal(0, doc.Summary.SkippedRecordsCount);

        // Verify duplicate filenames in distinct media
        var readmeNodes = doc.Records.Where(r => string.Equals(r.Name, "readme.txt", StringComparison.Ordinal)).ToList();
        Assert.Equal(2, readmeNodes.Count);

        // Every node must have a unique stable Id
        var ids = doc.Records.Select(r => r.Id).ToList();
        Assert.Equal(ids.Count, ids.Distinct(StringComparer.Ordinal).Count());

        // Verify each duplicate readme has a distinct parent
        var parentIds = readmeNodes.Select(r => r.ParentId?.ToString()).Distinct().ToList();
        Assert.Equal(2, parentIds.Count);

        // Delimiter-containing names survive the round trip
        Assert.Contains(doc.Records, r => string.Equals(r.Name, "vacation, beach.jpg", StringComparison.Ordinal));
        Assert.Contains(doc.Records, r => string.Equals(r.Name, "notes\t2026.txt", StringComparison.Ordinal));

        // Verify nested folder parenting
        var selects = doc.Records.Single(r => string.Equals(r.Name, "2026", StringComparison.Ordinal));
        var photos = doc.Records.Single(r => string.Equals(r.Name, "Photos", StringComparison.Ordinal));
        Assert.Equal(photos.Id, selects.ParentId);
        var skiTrip = doc.Records.Single(r => string.Equals(r.Name, "ski-trip.jpg", StringComparison.Ordinal));
        Assert.Equal(selects.Id, skiTrip.ParentId);

        // Verify metadata preservation on a leaf node
        var beach = doc.Records.Single(r => string.Equals(r.Name, "vacation, beach.jpg", StringComparison.Ordinal));
        Assert.Equal(2516582L, beach.Size);
        var beachProps = beach.Properties;
        Assert.Equal("JPEG image", beachProps["Kind"]);
        Assert.Equal("8BIM", beachProps["Creator"]);
        Assert.Equal("JPEG", beachProps["TypeCode"]);
        Assert.Equal("Summer trip", beachProps["Comments"]);
        Assert.Equal("Blue", beachProps["Label"]);
        Assert.Equal("2026-01-06 10:30:00", beachProps["DateModified"]);
        Assert.Equal("2025-12-20 08:15:00", beachProps["DateCreated"]);

        // Unicode names and comments are preserved
        var resume = doc.Records.Single(r => string.Equals(r.Name, "résumé.pdf", StringComparison.Ordinal));
        var resumeProps = resume.Properties;
        Assert.Equal("déjà vu — naïve", resumeProps["Comments"]);
        Assert.Contains(doc.Records, r => string.Equals(r.Name, "写真.jpg", StringComparison.Ordinal));

        // Explicit folder rows keep their kind and metadata
        Assert.Equal(CatalogRecordKind.Folder, photos.Kind);
        var photosProps = photos.Properties;
        Assert.Equal("Family photos", photosProps["Comments"]);
    }

    [Fact]
    public async Task ReadAsync_ReorderedColumnsAndMissingAttributes_ImportsCleanly()
    {
        var fixturePath = Path.Combine(AppContext.BaseDirectory, "Fixtures", "DiskCatalogMaker", "diskcatalogmaker-reordered-columns.txt");

        var doc = await ReadTextAsync(fixturePath);

        Assert.Equal(',', doc.Summary.DetectedDelimiter);
        Assert.False(doc.Summary.IsPartialReport);
        Assert.Equal(3, doc.Summary.ImportedRecordsCount);

        // Absent attributes are simply missing from properties, not fabricated
        var vacation = doc.Records.Single(r => string.Equals(r.Name, "vacation.jpg", StringComparison.Ordinal));
        var props = vacation.Properties;
        Assert.False(props.ContainsKey("Creator"));
        Assert.False(props.ContainsKey("Comments"));
        Assert.Equal("2026-01-06 10:30:00", props["DateModified"]);
    }

    [Fact]
    public async Task ReadAsync_HfsAndRelativePaths_ReconstructMacHierarchy()
    {
        var fixturePath = Path.Combine(AppContext.BaseDirectory, "Fixtures", "DiskCatalogMaker", "diskcatalogmaker-hfs-paths.txt");

        var doc = await ReadTextAsync(fixturePath);

        var mediaNodes = doc.Records.Where(r => r.Kind == CatalogRecordKind.Media).ToList();
        Assert.Equal(2, mediaNodes.Count);
        Assert.Contains(mediaNodes, m => string.Equals(m.Name, "ClassicDisk", StringComparison.Ordinal));
        Assert.Contains(mediaNodes, m => string.Equals(m.Name, "ModernDisk", StringComparison.Ordinal));

        // HFS colon path nests under the explicit folder row
        var finder = doc.Records.Single(r => string.Equals(r.Name, "Finder", StringComparison.Ordinal));
        var systemFolder = doc.Records.Single(r => string.Equals(r.Name, "System Folder", StringComparison.Ordinal));
        Assert.Equal(CatalogRecordKind.Folder, systemFolder.Kind);
        Assert.Equal(systemFolder.Id, finder.ParentId);
        var finderProps = finder.Properties;
        Assert.Equal("ClassicDisk", finderProps["Volume"]);

        // Relative path resolves against the Disk column
        var readme = doc.Records.Single(r => string.Equals(r.Name, "readme.txt", StringComparison.Ordinal));
        var modernDisk = mediaNodes.Single(m => string.Equals(m.Name, "ModernDisk", StringComparison.Ordinal));
        var documents = doc.Records.Single(r => string.Equals(r.Name, "Documents", StringComparison.Ordinal));
        Assert.Equal(documents.Id, readme.ParentId);
        Assert.Equal(modernDisk.Id, documents.ParentId);
    }

    [Fact]
    public async Task ReadAsync_GermanLocalizedExport_PreservesHierarchyAndMetadata()
    {
        var fixturePath = Path.Combine(AppContext.BaseDirectory, "Fixtures", "DiskCatalogMaker", "diskcatalogmaker-localized-de.txt");

        var doc = await ReadTextAsync(fixturePath);

        Assert.Equal(';', doc.Summary.DetectedDelimiter);

        var media = doc.Records.Single(r => r.Kind == CatalogRecordKind.Media);
        Assert.Equal("Sicherung 2026", media.Name);

        var bilanz = doc.Records.Single(r => string.Equals(r.Name, "bilanz.pdf", StringComparison.Ordinal));
        Assert.Equal(Convert.ToInt64(Math.Round(12.5 * 1024 * 1024)), bilanz.Size);

        var notizenNodes = doc.Records.Where(r => string.Equals(r.Name, "notizen.txt", StringComparison.Ordinal)).ToList();
        Assert.Equal(2, notizenNodes.Count);
        Assert.NotEqual(notizenNodes[0].ParentId, notizenNodes[1].ParentId);
    }

    [Fact]
    public async Task ReadAsync_PartialAndInvalidRows_SynthesizesFoldersAndSummarizesSkipped()
    {
        var fixturePath = Path.Combine(AppContext.BaseDirectory, "Fixtures", "DiskCatalogMaker", "diskcatalogmaker-partial-invalid.txt");

        var doc = await ReadTextAsync(fixturePath);

        Assert.True(doc.Summary.IsPartialReport);
        Assert.Equal(4, doc.Summary.TotalRecordsRead);
        Assert.Equal(2, doc.Summary.ImportedRecordsCount);
        Assert.Equal(2, doc.Summary.SkippedRecordsCount);
        Assert.NotEmpty(doc.Summary.SkippedReasons);
        Assert.Contains(doc.Summary.UnsupportedFields, f => string.Equals(f, "Thumbnail", StringComparison.Ordinal));

        // Verify intermediate folder nodes were synthesized
        var folderNodes = doc.Records.Where(r => r.Kind == CatalogRecordKind.Folder).ToList();
        Assert.Contains(folderNodes, f => string.Equals(f.Name, "Deep", StringComparison.Ordinal));
        Assert.Contains(folderNodes, f => string.Equals(f.Name, "Nested", StringComparison.Ordinal));
    }

    [Fact]
    public async Task ReadAsync_MissingPathColumn_FailsWithDescriptiveError()
    {
        var fixturePath = Path.Combine(AppContext.BaseDirectory, "Fixtures", "DiskCatalogMaker", "diskcatalogmaker-missing-path.txt");

        var failure = await Assert.ThrowsAsync<DiskCatalogMakerMissingPathColumnException>(() => ReadTextAsync(fixturePath));

        Assert.Contains("Path", failure.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ReadAsync_HeaderOnlyReport_FailsWithEmptyReportError()
    {
        var text = "Name\tPath\tSize\r\n";

        var failure = await Assert.ThrowsAsync<DiskCatalogMakerEmptyReportException>(() => ReadTextAsync(System.Text.Encoding.UTF8.GetBytes(text)));

        Assert.Contains("no data rows", failure.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ReadAsync_CancelledToken_ThrowsOperationCanceled()
    {
        var fixturePath = Path.Combine(AppContext.BaseDirectory, "Fixtures", "DiskCatalogMaker", "diskcatalogmaker-standard-en.txt");
        var canceled = new CancellationToken(canceled: true);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => ReadTextAsync(fixturePath, cancellationToken: canceled));
    }

    [Fact]
    public void SplitMacPath_HandlesPosixVolumesRelativeAndHfsForms()
    {
        Assert.Equal(
            ["Archive Disk 1", "Photos", "pic.jpg"],
            DiskCatalogMakerHierarchyBuilder.SplitMacPath("/Volumes/Archive Disk 1/Photos/pic.jpg"));
        Assert.Equal(
            ["Disk", "Docs", "a.txt"],
            DiskCatalogMakerHierarchyBuilder.SplitMacPath("Disk/Docs/a.txt"));
        Assert.Equal(
            ["ClassicDisk", "System Folder", "Finder"],
            DiskCatalogMakerHierarchyBuilder.SplitMacPath("ClassicDisk:System Folder:Finder"));
        Assert.Equal(
            ["Volumes", "Docs", "a.txt"],
            DiskCatalogMakerHierarchyBuilder.SplitMacPath("Volumes/Docs/a.txt"));
        Assert.Equal(
            ["Volumes", "Docs", "a.txt"],
            DiskCatalogMakerHierarchyBuilder.SplitMacPath("Volumes:Docs:a.txt"));
        Assert.Equal(
            ["Disk", "Photos"],
            DiskCatalogMakerHierarchyBuilder.SplitMacPath("/Volumes/Disk/Photos/"));
    }

    [Theory]
    [InlineData("/Volumes/Disk/Docs/", "/Volumes/Disk/Docs/readme.txt")]
    [InlineData("Disk:Docs:", "Disk:Docs:readme.txt")]
    [InlineData(":Docs:", ":Docs:readme.txt")]
    public void Build_ExplicitDiskWithAbsoluteOrRelativePaths_DoesNotDuplicateMedia(string folderPath, string filePath)
    {
        var document = DiskCatalogMakerHierarchyBuilder.Build(
            [["Name", "Path", "Kind", "Disk"],
             ["Docs", folderPath, "", "Disk"],
             ["readme.txt", filePath, "Plain text", "Disk"]], '\t');

        var media = Assert.Single(document.Records, row => row.Kind == CatalogRecordKind.Media);
        var folder = Assert.Single(document.Records, row => row.Kind == CatalogRecordKind.Folder);
        var file = Assert.Single(document.Records, row => row.Kind == CatalogRecordKind.File);
        Assert.Equal("Docs", folder.Name);
        Assert.Equal(media.Id, folder.ParentId);
        Assert.Equal(folder.Id, file.ParentId);
        Assert.False(document.Summary.IsPartialReport);
    }

    [Theory]
    [InlineData("/Volumes/Disk/")]
    [InlineData("Disk:")]
    public void Build_VolumeRow_UpdatesMediaWithoutCreatingDuplicateFolder(string rootPath)
    {
        var document = DiskCatalogMakerHierarchyBuilder.Build(
            [["Name", "Path", "Size", "Kind", "Comments"],
             ["Disk", rootPath, "4096", "Folder", "Archive"],
             ["readme.txt", rootPath + "readme.txt", "1", "Plain text", ""]], '\t');

        Assert.Equal(2, document.Records.Count);
        var media = Assert.Single(document.Records, row => row.Kind == CatalogRecordKind.Media);
        var file = Assert.Single(document.Records, row => row.Kind == CatalogRecordKind.File);
        Assert.Equal(media.Id, file.ParentId);
        Assert.Equal(4096L, media.Size);
        var properties = media.Properties;
        Assert.Equal("Archive", properties["Comments"]);
        Assert.False(document.Summary.IsPartialReport);
    }

    [Fact]
    public void Build_CaseDistinctFolders_TracksMissingFoldersSeparately()
    {
        var document = DiskCatalogMakerHierarchyBuilder.Build(
            [["Name", "Path", "Kind"],
             ["a.txt", "/Volumes/Disk/docs/a.txt", "Plain text"],
             ["Docs", "/Volumes/Disk/Docs", "Folder"]], '\t');

        Assert.Equal(2, document.Records.Count(row => row.Kind == CatalogRecordKind.Folder));
        Assert.True(document.Summary.IsPartialReport);
    }

    [Fact]
    public void Build_CaseDistinctLeafAndParentNames_PreservesParentFolder()
    {
        var document = DiskCatalogMakerHierarchyBuilder.Build(
            [["Name", "Path", "Kind"],
             ["DOCS", "/Volumes/Disk/docs", "Folder"],
             ["README", "/Volumes/Disk/docs/DOCS/readme", "Plain text"]], '\t');

        var parent = Assert.Single(document.Records, row => Equals(row.Name, "docs"));
        var folder = Assert.Single(document.Records, row => Equals(row.Name, "DOCS"));
        var fileParent = Assert.Single(document.Records, row => Equals(row.Name, "readme"));
        var file = Assert.Single(document.Records, row => row.Kind == CatalogRecordKind.File);
        Assert.Equal(parent.Id, folder.ParentId);
        Assert.Equal(folder.Id, fileParent.ParentId);
        Assert.Equal(fileParent.Id, file.ParentId);
    }

    [Fact]
    public void NormalizeDate_ParsesSlashMonthFirstAndDotDayFirst()
    {
        Assert.Equal("2026-01-06 10:30:00", DiskCatalogMakerHierarchyBuilder.NormalizeDate("01/06/2026 10:30:00"));
        Assert.Equal("2026-01-06 10:00:00", DiskCatalogMakerHierarchyBuilder.NormalizeDate("06.01.2026 10:00:00"));
        Assert.Equal("2026-01-06 10:30:00", DiskCatalogMakerHierarchyBuilder.NormalizeDate("2026-01-06 10:30:00"));
        Assert.Equal("not a date", DiskCatalogMakerHierarchyBuilder.NormalizeDate("not a date"));
    }

}
