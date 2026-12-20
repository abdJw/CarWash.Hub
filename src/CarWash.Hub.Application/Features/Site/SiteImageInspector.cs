using System.Buffers.Binary;
using System.Text;
using CarWash.Hub.Domain.Entities.Site;

namespace CarWash.Hub.Application.Features.Site;

/// <summary>Why an uploaded picture was refused.</summary>
/// <remarks>Layer: Application.</remarks>
public enum SiteImageProblem
{
    /// <summary>Nothing wrong.</summary>
    None = 0,

    /// <summary>Larger than <see cref="SiteMedia.MaxBytes"/>.</summary>
    TooLarge = 1,

    /// <summary>Not a PNG, JPEG or WebP file - whatever its name says.</summary>
    UnsupportedType = 2,

    /// <summary>The header is damaged or cut short.</summary>
    Unreadable = 3,

    /// <summary>Wider or taller than <see cref="SiteMedia.MaxDimension"/>.</summary>
    TooManyPixels = 4,

    /// <summary>A JPEG that relies on EXIF orientation to display upright.</summary>
    Rotated = 5,
}

/// <summary>An uploaded picture, checked and cleaned.</summary>
/// <param name="Problem">Why it was refused, or <see cref="SiteImageProblem.None"/>.</param>
/// <param name="ContentType">Its real content type.</param>
/// <param name="Width">Its width in pixels.</param>
/// <param name="Height">Its height in pixels.</param>
/// <param name="Data">Its bytes with metadata removed.</param>
/// <remarks>Layer: Application.</remarks>
public sealed record SiteImageInspection(SiteImageProblem Problem, string ContentType, int Width, int Height, byte[] Data)
{
    /// <summary>A refusal.</summary>
    /// <param name="problem">Why.</param>
    /// <returns>The inspection.</returns>
    public static SiteImageInspection Refused(SiteImageProblem problem) => new(problem, string.Empty, 0, 0, []);
}

/// <summary>Checks an uploaded picture and strips the metadata a photo carries.</summary>
/// <remarks>
/// Layer: Application.
/// <para>
/// <b>The type comes from the bytes, never from the file name or the browser.</b> Only PNG, JPEG and
/// WebP are accepted: SVG can carry script and GIF is not worth the risk. The size is read from the
/// header, so no image library decodes untrusted pixels on the server.
/// </para>
/// <para>
/// <b>Metadata is removed, not the picture re-encoded.</b> A phone photo's EXIF block can hold the
/// GPS position it was taken at; JPEG APP1/APP13 segments and comments, PNG text and EXIF chunks, and
/// WebP EXIF/XMP chunks are dropped. Because nothing is re-encoded, a JPEG that only displays upright
/// thanks to its EXIF orientation would turn sideways once the EXIF is gone, so it is refused with a
/// request to save it upright.
/// </para>
/// </remarks>
public static class SiteImageInspector
{
    /// <summary>PNG.</summary>
    public const string Png = "image/png";

    /// <summary>JPEG.</summary>
    public const string Jpeg = "image/jpeg";

    /// <summary>WebP.</summary>
    public const string WebP = "image/webp";

    private static readonly byte[] PngSignature = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
    private static readonly HashSet<string> PngDroppedChunks = new(StringComparer.Ordinal) { "tEXt", "iTXt", "zTXt", "eXIf", "tIME" };

    /// <summary>Checks and cleans an uploaded picture.</summary>
    /// <param name="data">The file's bytes.</param>
    /// <returns>The cleaned picture, or why it was refused.</returns>
    public static SiteImageInspection Inspect(byte[] data)
    {
        ArgumentNullException.ThrowIfNull(data);

        if (data.Length > SiteMedia.MaxBytes)
        {
            return SiteImageInspection.Refused(SiteImageProblem.TooLarge);
        }

        try
        {
            var result = data.AsSpan().StartsWith(PngSignature) ? InspectPng(data)
                : data.Length > 3 && data[0] == 0xFF && data[1] == 0xD8 && data[2] == 0xFF ? InspectJpeg(data)
                : data.Length > 12 && Ascii(data, 0, 4) == "RIFF" && Ascii(data, 8, 4) == "WEBP" ? InspectWebP(data)
                : SiteImageInspection.Refused(SiteImageProblem.UnsupportedType);

            if (result.Problem == SiteImageProblem.None && (result.Width <= 0 || result.Height <= 0))
            {
                return SiteImageInspection.Refused(SiteImageProblem.Unreadable);
            }

            return result.Problem == SiteImageProblem.None && (result.Width > SiteMedia.MaxDimension || result.Height > SiteMedia.MaxDimension)
                ? SiteImageInspection.Refused(SiteImageProblem.TooManyPixels)
                : result;
        }
        catch (Exception exception) when (exception is ArgumentOutOfRangeException or IndexOutOfRangeException or OverflowException)
        {
            return SiteImageInspection.Refused(SiteImageProblem.Unreadable);
        }
    }

    private static string Ascii(byte[] data, int offset, int length) => Encoding.ASCII.GetString(data, offset, length);

    // PNG: signature, then chunks of [length][type][data][crc]. IHDR comes first and holds the size.
    private static SiteImageInspection InspectPng(byte[] data)
    {
        if (data.Length < 33 || Ascii(data, 12, 4) != "IHDR")
        {
            return SiteImageInspection.Refused(SiteImageProblem.Unreadable);
        }

        var width = BinaryPrimitives.ReadInt32BigEndian(data.AsSpan(16, 4));
        var height = BinaryPrimitives.ReadInt32BigEndian(data.AsSpan(20, 4));

        using var output = new MemoryStream(data.Length);
        output.Write(PngSignature);
        var offset = PngSignature.Length;
        var sawEnd = false;

        while (offset + 12 <= data.Length)
        {
            var length = BinaryPrimitives.ReadInt32BigEndian(data.AsSpan(offset, 4));
            if (length < 0 || offset + 12L + length > data.Length)
            {
                return SiteImageInspection.Refused(SiteImageProblem.Unreadable);
            }

            var type = Ascii(data, offset + 4, 4);
            var total = 12 + length;
            if (!PngDroppedChunks.Contains(type))
            {
                output.Write(data, offset, total);
            }

            offset += total;
            if (type == "IEND")
            {
                sawEnd = true;
                break;
            }
        }

        return sawEnd
            ? new SiteImageInspection(SiteImageProblem.None, Png, width, height, output.ToArray())
            : SiteImageInspection.Refused(SiteImageProblem.Unreadable);
    }

    // JPEG: markers FFxx; most carry a two-byte length. Everything from start-of-scan on is copied
    // as it is - that is the picture. The size is in the start-of-frame segment.
    private static SiteImageInspection InspectJpeg(byte[] data)
    {
        using var output = new MemoryStream(data.Length);
        output.WriteByte(0xFF);
        output.WriteByte(0xD8);
        var offset = 2;
        int width = 0, height = 0;

        while (offset + 4 <= data.Length)
        {
            if (data[offset] != 0xFF)
            {
                return SiteImageInspection.Refused(SiteImageProblem.Unreadable);
            }

            var marker = data[offset + 1];
            if (marker == 0xFF)
            {
                offset++; // fill byte
                continue;
            }

            if (marker is 0xD8 or 0x01 or (>= 0xD0 and <= 0xD7))
            {
                output.Write(data, offset, 2);
                offset += 2;
                continue;
            }

            if (marker == 0xD9)
            {
                break;
            }

            var length = BinaryPrimitives.ReadUInt16BigEndian(data.AsSpan(offset + 2, 2));
            if (length < 2 || offset + 2 + length > data.Length)
            {
                return SiteImageInspection.Refused(SiteImageProblem.Unreadable);
            }

            var segment = data.AsSpan(offset + 4, length - 2);

            if (marker is (>= 0xC0 and <= 0xC3) or (>= 0xC5 and <= 0xC7) or (>= 0xC9 and <= 0xCB) or (>= 0xCD and <= 0xCF))
            {
                height = BinaryPrimitives.ReadUInt16BigEndian(segment.Slice(1, 2));
                width = BinaryPrimitives.ReadUInt16BigEndian(segment.Slice(3, 2));
            }

            if (marker == 0xE1 && ExifOrientation(segment) is { } orientation && orientation != 1)
            {
                return SiteImageInspection.Refused(SiteImageProblem.Rotated);
            }

            // APP1 (EXIF, XMP), APP13 (IPTC) and comments go; everything else - including the ICC
            // colour profile in APP2 - stays.
            var dropped = marker is 0xE1 or 0xED or 0xFE;
            if (!dropped)
            {
                output.Write(data, offset, 2 + length);
            }

            offset += 2 + length;

            if (marker == 0xDA)
            {
                output.Write(data, offset, data.Length - offset);
                return new SiteImageInspection(SiteImageProblem.None, Jpeg, width, height, output.ToArray());
            }
        }

        return SiteImageInspection.Refused(SiteImageProblem.Unreadable);
    }

    // The orientation tag (0x0112) of an EXIF APP1 segment, or null.
    private static int? ExifOrientation(ReadOnlySpan<byte> segment)
    {
        if (segment.Length < 14 || !segment[..6].SequenceEqual("Exif\0\0"u8))
        {
            return null;
        }

        var tiff = segment[6..];
        var little = tiff[0] == 'I' && tiff[1] == 'I';
        if (!little && !(tiff[0] == 'M' && tiff[1] == 'M'))
        {
            return null;
        }

        ushort U16(ReadOnlySpan<byte> s) => little ? BinaryPrimitives.ReadUInt16LittleEndian(s) : BinaryPrimitives.ReadUInt16BigEndian(s);
        uint U32(ReadOnlySpan<byte> s) => little ? BinaryPrimitives.ReadUInt32LittleEndian(s) : BinaryPrimitives.ReadUInt32BigEndian(s);

        var ifd = U32(tiff.Slice(4, 4));
        if (ifd + 2 > tiff.Length)
        {
            return null;
        }

        var count = U16(tiff.Slice((int)ifd, 2));
        for (var i = 0; i < count; i++)
        {
            var entry = (int)ifd + 2 + (i * 12);
            if (entry + 12 > tiff.Length)
            {
                return null;
            }

            if (U16(tiff.Slice(entry, 2)) == 0x0112)
            {
                return U16(tiff.Slice(entry + 8, 2));
            }
        }

        return null;
    }

    // WebP: RIFF container of chunks. VP8 / VP8L / VP8X give the size; EXIF and XMP chunks are
    // dropped and their flags cleared in VP8X, then the RIFF size is rewritten.
    private static SiteImageInspection InspectWebP(byte[] data)
    {
        int width = 0, height = 0;
        var chunks = new List<(string Type, int Offset, int Total)>();
        var offset = 12;

        while (offset + 8 <= data.Length)
        {
            var type = Ascii(data, offset, 4);
            var size = BinaryPrimitives.ReadInt32LittleEndian(data.AsSpan(offset + 4, 4));
            if (size < 0 || offset + 8L + size > data.Length)
            {
                return SiteImageInspection.Refused(SiteImageProblem.Unreadable);
            }

            var body = data.AsSpan(offset + 8, size);
            switch (type)
            {
                case "VP8X" when size >= 10:
                    width = 1 + (body[4] | (body[5] << 8) | (body[6] << 16));
                    height = 1 + (body[7] | (body[8] << 8) | (body[9] << 16));
                    break;
                case "VP8 " when size >= 10 && width == 0:
                    width = BinaryPrimitives.ReadUInt16LittleEndian(body.Slice(6, 2)) & 0x3FFF;
                    height = BinaryPrimitives.ReadUInt16LittleEndian(body.Slice(8, 2)) & 0x3FFF;
                    break;
                case "VP8L" when size >= 5 && width == 0 && body[0] == 0x2F:
                    width = 1 + (((body[2] & 0x3F) << 8) | body[1]);
                    height = 1 + (((body[4] & 0x0F) << 10) | (body[3] << 2) | ((body[2] & 0xC0) >> 6));
                    break;
            }

            var total = 8 + size + (size & 1);
            chunks.Add((type, offset, Math.Min(total, data.Length - offset)));
            offset += total;
        }

        using var output = new MemoryStream(data.Length);
        output.Write(data, 0, 12);
        foreach (var (type, chunkOffset, total) in chunks)
        {
            if (type is "EXIF" or "XMP ")
            {
                continue;
            }

            var start = (int)output.Position;
            output.Write(data, chunkOffset, total);
            if (type == "VP8X")
            {
                var buffer = output.GetBuffer();
                buffer[start + 8] = (byte)(buffer[start + 8] & ~0x0C); // clear the EXIF and XMP flags
            }
        }

        var cleaned = output.ToArray();
        BinaryPrimitives.WriteInt32LittleEndian(cleaned.AsSpan(4, 4), cleaned.Length - 8);
        return new SiteImageInspection(SiteImageProblem.None, WebP, width, height, cleaned);
    }
}
