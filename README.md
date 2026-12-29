# PhotosSorter

A small command line tool that sorts photos and videos into folders by date, like `2021/01`,
using the real shooting date.

> **Note:** based on the original work by **[JonathanMenzel](https://github.com/JonathanMenzel)** (2022), modernized and remade by **[Claude](https://claude.com/claude-code)** (2026).

```text
Phone/                              Phone/
├── IMG_20210112_143000.jpg         ├── 2019/
├── holiday.jpg          ──────►    │   └── 07/holiday.jpg        (EXIF date)
├── VID_20210115_101500.mp4         ├── 2020/
└── 20200301_101010.jpg             │   └── 03/20200301_101010.jpg
                                    └── 2021/
                                        └── 01/
                                            ├── IMG_20210112_143000.jpg
                                            └── VID_20210115_101500.mp4
```

## Features

- **Finds the right date**: EXIF and video metadata first, then the date in the file name
  (`IMG_20210112_…`, `20210112_…`, `IMG-20210112-WA…`, `Screenshot_2021-01-12…`), and the
  modification date only as a last resort.
- **Safe**: never overwrites or deletes a file. Identical files are skipped, different files with
  the same name are renamed (`IMG_0001 (1).jpg`). A `--dry-run` mode shows what would be done.
- **Photos, RAW and videos**: JPEG, HEIC, PNG, DNG, CR2, NEF, ARW, MP4, MOV... Other files are left alone, unless `--all-files` is used.
- **Flexible**: move or copy, sort in place or into another folder, `year`, `year/month` or
  `year/month/day` folders, sub folders included or not.
- **Traceable**: a CSV report of everything that was done, to check or undo a sort.
- Runs on Windows, Linux and macOS.

## Installation

### Download

Download the executable for your system from the [releases](https://github.com/JonathanMenzel/PhotosSorter/releases) page. It is
self-contained: there is nothing else to install.

### As a .NET tool

If you have the [.NET 11 runtime](https://dot.net), you can install PhotosSorter as a global tool,
so that the `PhotosSorter` command is available everywhere. Download the `.nupkg` file from the
[releases](https://github.com/JonathanMenzel/PhotosSorter/releases) page, then, from the folder containing it:

```bash
dotnet tool install --global PhotosSorter --add-source .
```

To update it later, download the new `.nupkg` and run the same command with `update` instead of `install`.

### From source

You need the [.NET 11 SDK](https://dot.net).

```bash
git clone https://github.com/JonathanMenzel/PhotosSorter.git
cd PhotosSorter
dotnet run --project src/PhotosSorter -- --help
```

To install your own build as a .NET tool:

```bash
dotnet pack src/PhotosSorter -c Release -o artifacts
dotnet tool install --global PhotosSorter --add-source ./artifacts
```

## Usage

```bash
# Look first: nothing is changed
PhotosSorter ~/Pictures/Phone --dry-run

# Then sort, sub folders included
PhotosSorter ~/Pictures/Phone --recursive
```

```text
4 files found.
[ 25 %] Moving 20200301_101010.jpg to 2020/03/20200301_101010.jpg
[ 50 %] Moving IMG_20210112_143000.jpg to 2021/01/IMG_20210112_143000.jpg
[ 75 %] Moving VID_20210115_101500.mp4 to 2021/01/VID_20210115_101500.mp4
[100 %] Moving holiday.jpg to 2019/07/holiday.jpg

Moved:                    4 (renamed: 0)
Already sorted:           0
Duplicates skipped:       0
Left in place (no date):  0
Errors:                   0
```

Main options:

| Option                    | Description |
| ------------------------- | ----------- |
| `-n`, `--dry-run`         | Show what would be done, without changing anything. |
| `-r`, `--recursive`       | Also sort the files of the sub folders. |
| `-o`, `--output <folder>` | Create the date folders somewhere else. |
| `-c`, `--copy`            | Copy instead of moving. |
| `-l`, `--layout <layout>` | `year`, `year-month` (default) or `year-month-day`. |
| `-a`, `--all-files`       | Sort every file, not only the photos and videos. |
| `--report <file>`         | Write a CSV report of what was done, in a new file. |

See the **[command line reference](https://github.com/JonathanMenzel/PhotosSorter/blob/main/docs/cli.md)** for all the options, how the date is found,
the exit codes and more examples.

## Development

```bash
dotnet build
dotnet test
```

The code is in [`src/PhotosSorter`](https://github.com/JonathanMenzel/PhotosSorter/tree/main/src/PhotosSorter), the tests in
[`tests/PhotosSorter.Tests`](https://github.com/JonathanMenzel/PhotosSorter/tree/main/tests/PhotosSorter.Tests). The main parts are:

| File | Role |
| ---- | ---- |
| `Program.cs` | Command line definition ([System.CommandLine](https://github.com/dotnet/command-line-api)). |
| `Sorter.cs` | Finds the files, their date and their destination, then moves or copies them. |
| `MetadataDateReader.cs` | Reads the EXIF and video dates ([MetadataExtractor](https://github.com/drewnoakes/metadata-extractor-dotnet)). |
| `FileNameDateParser.cs` | Finds a date in a file name. |
| `ConsoleReporter.cs`, `CsvReport.cs` | Console output and CSV report. |

The code style is described in [`.editorconfig`](https://github.com/JonathanMenzel/PhotosSorter/blob/main/.editorconfig) and checked at build time:
a style violation fails the build, like any other warning.

Publishing a version: push a `v*` tag (for example `v1.0.0`), and the release workflow builds the
executables, with the version of the tag, and attaches them to a GitHub release.

## License

[MIT](https://github.com/JonathanMenzel/PhotosSorter/blob/main/LICENSE)
