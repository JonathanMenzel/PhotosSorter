using System.Buffers.Binary;
using System.Text;

namespace PhotosSorter.Tests;

/// <summary>
/// Builds the smallest files that have a date in their metadata.
/// </summary>
public static class TestFiles
{
    /// <summary>
    /// A TIFF, the base of most RAW formats: a modification date, an embedded image without any date,
    /// then the EXIF with the shooting date.
    /// </summary>
    public static byte[] Raw(string modified, string? taken)
    {
        var file = new byte[400];
        "II*\0"u8.CopyTo(file);
        WriteLittle(4, 8);

        WriteEntries(8, (0x0132, 2, 20, 100), (0x014A, 4, 1, 140), (0x8769, 4, 1, 170));
        Encoding.ASCII.GetBytes(modified).CopyTo(file, 100);
        WriteEntries(140, (0x0100, 4, 1, 6000));

        if (taken != null)
        {
            WriteEntries(170, (0x9003, 2, 20, 200));
            Encoding.ASCII.GetBytes(taken).CopyTo(file, 200);
        }

        return file;

        void WriteLittle(int offset, int value) => BinaryPrimitives.WriteInt32LittleEndian(file.AsSpan(offset), value);

        void WriteEntries(int offset, params (int Tag, int Type, int Count, int Value)[] entries)
        {
            BinaryPrimitives.WriteInt16LittleEndian(file.AsSpan(offset), (short)entries.Length);
            offset += 2;
            foreach (var (tag, type, count, value) in entries)
            {
                BinaryPrimitives.WriteUInt16LittleEndian(file.AsSpan(offset), (ushort)tag);
                BinaryPrimitives.WriteInt16LittleEndian(file.AsSpan(offset + 2), (short)type);
                WriteLittle(offset + 4, count);
                WriteLittle(offset + 8, value);
                offset += 12;
            }
        }
    }

    /// <summary>A MOV with the UTC date of the header, and optionally the date written by iPhones.</summary>
    public static byte[] Mov(DateTime createdUtc, string? appleDate = null)
    {
        var header = new byte[100];
        var seconds = (uint)(createdUtc - new DateTime(1904, 1, 1)).TotalSeconds;
        Big(seconds).CopyTo(header, 4);
        Big(seconds).CopyTo(header, 8);
        Big(1000).CopyTo(header, 12);

        var movie = Box("mvhd", header);
        if (appleDate != null)
        {
            var key = Box("mdta", "com.apple.quicktime.creationdate"u8.ToArray());
            var value = Box("data", [.. Big(1), .. Big(0), .. Encoding.UTF8.GetBytes(appleDate)]);
            byte[] item = [.. Big((uint)value.Length + 8), .. Big(1), .. value];
            var handler = Box("hdlr", [.. new byte[8], .. "mdta"u8, .. new byte[13]]);
            movie = [.. movie, .. Box("meta", [.. handler, .. Box("keys", [.. Big(0), .. Big(1), .. key]), .. Box("ilst", item)])];
        }

        return [.. Box("ftyp", [.. "qt  "u8, .. Big(0), .. "qt  "u8]), .. Box("moov", movie), .. new byte[64]];
    }

    /// <summary>An AVI with the date written by cameras, like "Tue Jan 12 14:30:00 2021".</summary>
    public static byte[] Avi(string date)
    {
        var header = Chunk("LIST", [.. "hdrl"u8, .. Chunk("avih", new byte[56]), .. Chunk("IDIT", Encoding.ASCII.GetBytes(date + "\n\0"))]);
        return Chunk("RIFF", [.. "AVI "u8, .. header]);
    }

    private static byte[] Big(uint value)
    {
        var bytes = new byte[4];
        BinaryPrimitives.WriteUInt32BigEndian(bytes, value);
        return bytes;
    }

    private static byte[] Box(string type, byte[] content)
    {
        return [.. Big((uint)content.Length + 8), .. Encoding.ASCII.GetBytes(type), .. content];
    }

    private static byte[] Chunk(string type, byte[] content)
    {
        var size = new byte[4];
        BinaryPrimitives.WriteInt32LittleEndian(size, content.Length);
        return [.. Encoding.ASCII.GetBytes(type), .. size, .. content, .. new byte[content.Length % 2]];
    }
}
