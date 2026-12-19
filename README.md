[![License](https://img.shields.io/github/license/SkyCD/SkyCD.Plugin.FileFormat.DiskCatalogMaker?style=flat-square)](LICENSE)
[![Latest release](https://img.shields.io/github/v/release/SkyCD/SkyCD.Plugin.FileFormat.DiskCatalogMaker?style=flat-square)](https://github.com/SkyCD/SkyCD.Plugin.FileFormat.DiskCatalogMaker/releases)
[![Build status](https://img.shields.io/github/actions/workflow/status/SkyCD/SkyCD.Plugin.FileFormat.DiskCatalogMaker/nuget.yml?branch=main&style=flat-square)](https://github.com/SkyCD/SkyCD.Plugin.FileFormat.DiskCatalogMaker/actions/workflows/nuget.yml?branch=main)
[![Downloads](https://img.shields.io/github/downloads/SkyCD/SkyCD.Plugin.FileFormat.DiskCatalogMaker/total?style=flat-square)](https://github.com/SkyCD/SkyCD.Plugin.FileFormat.DiskCatalogMaker/releases)
[![SkyCD v3.0+](https://img.shields.io/badge/SkyCD-v3.0%2B-blue?style=flat-square)](https://github.com/SkyCD/SkyCD/releases)

# DiskCatalogMaker Fileformats (readonly)

This plugin lets SkyCD open catalogs made by [DiskCatalogMaker](https://diskcatalogmaker.com/), a
catalog program for [macOS](https://www.apple.com/macos/) that keeps one record of the files on your
discs, drives, disk images and network shares. Two kinds of file open in SkyCD: the program's own
catalog file (`.dcmf`, or a `.dcmd` package folder) and a plain text report exported from it.
Opening is read-only: SkyCD never changes the original file and cannot write either format back.

## Installation

### From the SkyCD marketplace (recommended)

1. Open SkyCD and go to **Options → Plugins**.
2. Search for "DiskCatalogMaker Fileformats (readonly)" in the marketplace and choose **Install**.
3. SkyCD activates the plugin; restart is not required.

### Manual installation

1. Download the latest `SkyCD.Plugin.FileFormat.DiskCatalogMaker.<version>.nupkg` from the
   [releases page](https://github.com/SkyCD/SkyCD.Plugin.FileFormat.DiskCatalogMaker/releases).
2. A `.nupkg` file is a ZIP archive: extract it and copy the files from `lib/net10.0/` (the plugin
   assembly, its `.deps.json`, and the five libraries it needs: `CsvHelper.dll`, `Humanizer.dll`,
   `UtfUnknown.dll`, `SkyCD.Text.Encodings.dll` and `SkyCD.Text.Formatting.dll`) into a new folder
   under your SkyCD plugin folder (set under **Options → Plugins → Plugin folder**). The package
   carries no copy of the SkyCD SDK assembly, because SkyCD provides that one itself.
3. In **Options → Plugins**, rescan the plugin folder if SkyCD does not pick the plugin up.

The same package is published to the SkyCD GitHub Packages feed, and the marketplace feed lists
every released version, so the marketplace route is the simplest one.

## Opening a catalog

Choose **File → Open**, set the file type list to **DiskCatalogMaker Catalog v5 (\*.dcmf, \*.dcmd)**,
**DiskCatalogMaker Text Export** or **All supported files**, and pick a file, for example
`MyDiscs.dcmf`. SkyCD loads it as an ordinary catalog. The plugin adds no settings page and no
window of its own.

## What this plugin supports

### Catalog files (`.dcmf`, `.dcmd`)

- **Recorded media**: each disc, CD, DVD, folder, disk image or network share in the catalog becomes
  a top level entry named after the media, carrying the media kind, the file system
  (HFS, HFS+, APFS, FAT, NTFS, UDF, ISO 9660 or network), the recorded total and free capacity, and
  the recorded creation and scan dates.
- **Folders and files** under each medium, with their sizes and the recorded created, modified and
  scan dates. macOS application packages import as folders, and aliases and archive members keep
  their kind.
- **Stored details** on **Properties**. An entry carries its full recorded path, the medium it came
  from, the classic Mac type and creator codes, comments, the Finder label by name (Orange, Red,
  Yellow, Blue, Purple, Green, Gray) and the POSIX permissions, when the catalog recorded them. An
  alias entry also carries its target path and, when stored, the server, user and mount point.
- **Package catalogs** (`.dcmd`): the folder is read when it contains `Catalog.dcm`. For entries
  with a stored preview image, the import records where the image sits inside the package and
  whether that file is present.
- **A summary of the import**: the volume and entry counts, the table counts and any warnings, such
  as entries whose parent folder is missing or that formed a loop; those entries are attached to the
  medium root instead of being dropped.

### Text reports (`.txt`, `.tsv`)

- Reports are matched by their column headings, so a report whose columns you reordered, hid or
  added to still imports. Heading labels are recognized in English, German, French, Spanish and
  Japanese.
- **Folders are rebuilt from the recorded path**, in both the `/Volumes/...` form and the classic
  colon separated Mac form, so the tree you see matches the one in the original program.
- **Recognized columns**: name, path, size, kind or type, created and modified dates, the Mac type
  and creator codes, comments, the Finder label, and the disc or volume name. Sizes written with
  localized units and dates written with slashes or dots are normalized to
  `yyyy-MM-dd HH:mm:ss`.
- **Problem rows are skipped, not fatal**: a row with no usable path is left out and its reason is
  listed in the import summary, and columns the plugin does not use are reported there too.
- **Other catalog programs are not mistaken for this format**: reports carrying checksum, tag,
  rating or catalog path columns, or the structural headings of other catalog tools, are left to
  their own plugins.

Not supported:

- **Saving back**: SkyCD cannot write or export these formats; the original file is never changed.
- **Other catalog versions**: only version 5 catalogs import. A catalog saved in a different version
  is rejected with a message.
- **Size limits**: a catalog file above 512 MiB, a single text value above 4 MiB, more than 4096
  tables, or more than 5,000,000 records in one table stops the import with a message.
- **Text reports without a path column**: the folder structure comes from that column, so the import
  fails when it is missing.
- **Broken catalog files**: duplicate identifiers, truncated records or overlapping data sections
  produce an error message instead of a half imported catalog.
- **Preview images**: for package catalogs the image location is recorded, but the images themselves
  are not copied into the SkyCD catalog.

## License

[MIT](LICENSE). Bundled dependencies retain their own licenses:

- [CsvHelper](third-party-licenses/CsvHelper) (MS-PL OR Apache-2.0)

## Contributing

- Report bugs and request features through [GitHub Issues](https://github.com/SkyCD/SkyCD.Plugin.FileFormat.DiskCatalogMaker/issues).
- To fix a bug or add a feature, fork the repository and open a pull request against `main`.
- Development setup: the current .NET SDK, at the version pinned in `global.json`. The plugin and its
  tests build from the published `SkyCD.SDK`, `SkyCD.Testing`, `SkyCD.Text.Encodings` and
  `SkyCD.Text.Formatting` packages, so no SkyCD checkout is needed. Restore needs access to the
  SkyCD GitHub Packages feed configured in `NuGet.Config`.
- Build and test. The repository has no solution file, so build the projects directly:

      dotnet build src/SkyCD.Plugin.FileFormat.DiskCatalogMaker/SkyCD.Plugin.FileFormat.DiskCatalogMaker.csproj -c Release
      dotnet test tests/SkyCD.Plugin.FileFormat.DiskCatalogMaker.Tests/SkyCD.Plugin.FileFormat.DiskCatalogMaker.Tests.csproj -c Release

  The tests read the sample catalog and report files under `tests/.../Fixtures/` and generate more of
  their own, so running them needs no DiskCatalogMaker installation.