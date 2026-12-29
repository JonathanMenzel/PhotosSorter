# Command line reference

```text
PhotosSorter <folder> [options]
```

PhotosSorter goes through the photos and videos of `<folder>` and moves each of them
into a folder named after its date, for example `2021/01`. By default the folders are
created inside `<folder>` itself.

**Try `--dry-run` first**: it shows everything that would be done, without touching any file.

## Arguments

| Argument   | Description                                         |
| ---------- | --------------------------------------------------- |
| `<folder>` | The folder containing the photos and videos to sort. It must exist. |

## Options

| Option                    | Description |
| ------------------------- | ----------- |
| `-o`, `--output <folder>` | Where to create the date folders. Default: `<folder>` itself. Created if needed. |
| `-r`, `--recursive`       | Also sort the files of the sub folders. |
| `-n`, `--dry-run`         | Show what would be done, without moving or copying anything. |
| `-c`, `--copy`            | Copy the files instead of moving them. The originals are left untouched. |
| `-l`, `--layout <layout>` | How to name the folders, see [Layouts](#layouts) (case does not matter). Default: `year-month`. |
| `-a`, `--all-files`       | Sort every file, not only the [photos and videos](#supported-files). |
| `--no-metadata`           | Do not read the EXIF and video metadata. Faster, but less reliable. |
| `--no-file-date`          | Never use the modification date of a file. Files without another date are left in place. |
| `--remove-empty-folders`  | After moving the files, remove the sub folders that became empty. Folders that were already empty are kept. |
| `--report <file>`         | Write what happened to every file in a new CSV file, see [Report](#report). |
| `-v`, `--verbose`         | Show more details, like the date used for each file and where it comes from. |
| `-q`, `--quiet`           | Only show the errors (and the summary if there are some). |
| `-h`, `-?`, `--help`      | Show the help. |
| `--version`               | Show the version. |

## How the date is found

For each file, the date is searched in this order, and the first one found is used:

1. **Metadata**: the shooting date stored in the file.
   - Photos: EXIF `DateTimeOriginal`, then `DateTimeDigitized`, then `DateTime`.
     In RAW files, the date is searched in all the embedded images.
   - Videos (MP4, MOV, 3GP...): the local date written by iPhones if there is one, otherwise the creation
     date of the QuickTime header, converted from UTC to the time zone of the computer.
   - AVI videos: the date of the header. The other formats (MKV, WMV, MTS, MPG...) use the next sources.
2. **File name**: a date written in the name, as phones and cameras do. For example:
   - `IMG_20210112_143000.jpg`, `VID_20210112_143000.mp4`, `PXL_20210112_143000123.jpg`
   - `20210112_143000.jpg`, `IMG20210112143000.jpg`
   - `IMG-20210112-WA0001.jpg`
   - `Screenshot_2021-01-12-14-30-00.png`, `Screenshot 2021-01-12 at 14.30.00.png`

   The date must be written year, month, day (`yyyyMMdd`, `yyyy-MM-dd`, `yyyy_MM_dd` or `yyyy.MM.dd`).
   Only the name of the file is read, never the names of its folders.
3. **Modification date** of the file, unless `--no-file-date` is used. This is the least reliable
   source: copying a file through some apps or services resets it.

A date before 2 January 1970 or in the future is considered invalid (these are almost always default
values written by a device), and the next source is tried. The EXIF date of a photo can be older, for
scanned photos: only the usual default values (like 1 January 1904 or 1970) are ignored.

If no date is found, the file is left in place.

## Layouts

| Layout           | Example folder |
| ---------------- | -------------- |
| `year`           | `2021`         |
| `year-month`     | `2021/01`      |
| `year-month-day` | `2021/01/12`   |

## Name conflicts and duplicates

PhotosSorter **never overwrites and never deletes a file**.

When a file with the same name already exists in the destination folder:

- if both files have exactly the same content, the file is **skipped** and left where it is;
- otherwise it is **renamed** by adding a number: `IMG_0001 (1).jpg`, `IMG_0001 (2).jpg`...

The dry-run takes this into account: two files that would go to the same place are shown as such.

With `--recursive`, files that are already in the right folder are reported as *already sorted*
and not touched. It is safe to run PhotosSorter several times on the same folder.

## Supported files

By default, only these extensions are sorted (case does not matter). Use `--all-files` to sort
everything, using the file name and the modification date for the files that have no metadata.

- **Photos**: `.jpg` `.jpeg` `.jfif` `.png` `.gif` `.bmp` `.tif` `.tiff` `.webp` `.heic` `.heif` `.avif`
- **RAW**: `.dng` `.cr2` `.cr3` `.crw` `.nef` `.nrw` `.arw` `.srf` `.sr2` `.orf` `.rw2` `.raf` `.pef` `.srw` `.x3f`
- **Videos**: `.mp4` `.m4v` `.mov` `.avi` `.mkv` `.webm` `.wmv` `.3gp` `.3g2` `.mts` `.m2ts` `.mpg` `.mpeg`

Hidden and system files, links (symbolic links and Windows junctions), and folders you do not have
access to, are ignored.

## Report

`--report <file>` writes a CSV file (UTF-8, comma separated) with one line per file.
The file is created before the sort: if it already exists or cannot be created, nothing is sorted.

| Column        | Content |
| ------------- | ------- |
| `status`      | `Moved`, `Copied`, `AlreadySorted`, `Duplicate`, `Undated`, `Failed` or `Pending` (not processed because the sort was interrupted). |
| `date`        | The date used, `yyyy-MM-dd HH:mm:ss`, or `yyyy-MM-dd` if it comes from the file name. |
| `date_source` | `Metadata`, `FileName` or `FileDate`. |
| `source`      | The full path of the file before the sort. |
| `destination` | The full path where the file was moved or copied. For a duplicate, the existing identical file. |
| `error`       | The error message, for the `Failed` lines. |
| `renamed`     | `yes` if a number was added to the name, because another file had the same one. |

The report can be used to check a sort, or to undo it by moving each `destination` back to its `source`.
In dry-run, the report shows what would have been done.

## Interrupting

`Ctrl+C` stops the sort cleanly after the current file. A file is never left half moved.
The summary and the report are still written.

## Exit codes

| Code  | Meaning |
| ----- | ------- |
| `0`   | Success. Files left in place because they have no date are not an error. |
| `1`   | Invalid command line (unknown option, missing folder...), or the report cannot be created. Nothing was sorted. |
| `2`   | The sort ran, but at least one file could not be moved or copied (see the errors). |
| `130` | Interrupted with `Ctrl+C` before the last file. |

## Examples

See what would happen, with the date used for each file:

```bash
PhotosSorter ~/Pictures/Phone --dry-run --verbose
```

Sort a folder and all its sub folders, in place:

```bash
PhotosSorter ~/Pictures/Phone --recursive
```

Copy the photos of a memory card into a library, one folder per day, keeping a report:

```bash
PhotosSorter /media/card/DCIM --recursive --copy --output ~/Pictures/Library --layout year-month-day --report import.csv
```

On Windows:

```powershell
PhotosSorter.exe "D:\Photos\To sort" --recursive --output "D:\Photos\Library"
```

Only sort the files whose date is really known (metadata or file name):

```bash
PhotosSorter ~/Pictures/Old --no-file-date
```
