using System.Buffers.Binary;
using System.Text;
using CarWash.Hub.Application.Features.Site;
using CarWash.Hub.Application.Features.Site.Catalog;
using CarWash.Hub.Domain.Entities.Site;

namespace CarWash.Hub.UnitTests.Site;

/// <summary>Uploads are judged by their bytes, measured from their headers, and stripped of photo metadata.</summary>
public sealed class SiteImageInspectorTests
{
    [Theory]
    [InlineData("logo.webp", "image/webp", 960, 450)]
    [InlineData("emblem.webp", "image/webp", 225, 245)]
    [InlineData("banner.webp", "image/webp", 820, 360)]
    [InlineData("hero.jpg", "image/jpeg", 1000, 1428)]
    [InlineData("about.jpg", "image/jpeg", 900, 1146)]
    [InlineData("machine.jpg", "image/jpeg", 1200, 1119)]
    public void The_template_pictures_pass_with_their_real_sizes(string resource, string type, int width, int height)
    {
        var result = SiteImageInspector.Inspect(Seed(resource));
        result.Problem.ShouldBe(SiteImageProblem.None);
        result.ContentType.ShouldBe(type);
        (result.Width, result.Height).ShouldBe((width, height));
    }

    [Fact]
    public void A_png_loses_its_text_chunks_and_keeps_its_picture()
    {
        var png = Png(Chunk("IHDR", Ihdr(64, 32)), Chunk("tEXt", Encoding.ASCII.GetBytes("Comment\0secret")), Chunk("IDAT", [1, 2, 3]), Chunk("IEND", []));
        var result = SiteImageInspector.Inspect(png);

        result.Problem.ShouldBe(SiteImageProblem.None);
        (result.Width, result.Height).ShouldBe((64, 32));
        Encoding.ASCII.GetString(result.Data).ShouldNotContain("secret");
        Encoding.ASCII.GetString(result.Data).ShouldContain("IDAT");
    }

    [Fact]
    public void A_jpeg_loses_its_exif_and_a_rotated_one_is_refused()
    {
        var upright = Jpeg(Exif(orientation: 1, gps: "GPS 31.95N 35.91E"));
        var cleaned = SiteImageInspector.Inspect(upright);
        cleaned.Problem.ShouldBe(SiteImageProblem.None);
        (cleaned.Width, cleaned.Height).ShouldBe((40, 30));
        Encoding.ASCII.GetString(cleaned.Data).ShouldNotContain("GPS");
        Encoding.ASCII.GetString(cleaned.Data).ShouldNotContain("Exif");

        SiteImageInspector.Inspect(Jpeg(Exif(orientation: 6, gps: string.Empty))).Problem.ShouldBe(SiteImageProblem.Rotated);
    }

    [Fact]
    public void Anything_but_png_jpeg_or_webp_is_refused_whatever_it_is_called()
    {
        SiteImageInspector.Inspect("<svg xmlns=\"http://www.w3.org/2000/svg\"><script/></svg>"u8.ToArray()).Problem.ShouldBe(SiteImageProblem.UnsupportedType);
        SiteImageInspector.Inspect("GIF89a\x01\x00\x01\x00"u8.ToArray()).Problem.ShouldBe(SiteImageProblem.UnsupportedType);
        SiteImageInspector.Inspect([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0]).Problem.ShouldBe(SiteImageProblem.Unreadable);
        SiteImageInspector.Inspect(new byte[SiteMedia.MaxBytes + 1]).Problem.ShouldBe(SiteImageProblem.TooLarge);
    }

    [Fact]
    public void A_picture_too_many_pixels_wide_is_refused()
    {
        var png = Png(Chunk("IHDR", Ihdr(SiteMedia.MaxDimension + 1, 10)), Chunk("IEND", []));
        SiteImageInspector.Inspect(png).Problem.ShouldBe(SiteImageProblem.TooManyPixels);
    }

    private static byte[] Seed(string name)
    {
        using var stream = typeof(CarWash.Hub.Persistence.Seeding.SiteContentSeeder).Assembly.GetManifestResourceStream("SiteSeed." + name)!;
        using var buffer = new MemoryStream();
        stream.CopyTo(buffer);
        return buffer.ToArray();
    }

    private static byte[] Png(params byte[][] chunks) => [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, .. chunks.SelectMany(c => c)];

    private static byte[] Ihdr(int width, int height)
    {
        var data = new byte[13];
        BinaryPrimitives.WriteInt32BigEndian(data.AsSpan(0, 4), width);
        BinaryPrimitives.WriteInt32BigEndian(data.AsSpan(4, 4), height);
        data[8] = 8;
        data[9] = 6;
        return data;
    }

    private static byte[] Chunk(string type, byte[] data)
    {
        var chunk = new byte[12 + data.Length];
        BinaryPrimitives.WriteInt32BigEndian(chunk.AsSpan(0, 4), data.Length);
        Encoding.ASCII.GetBytes(type).CopyTo(chunk, 4);
        data.CopyTo(chunk, 8);
        return chunk;
    }

    // A little-endian EXIF block with one IFD entry: the orientation, plus some text standing in for GPS.
    private static byte[] Exif(ushort orientation, string gps)
    {
        var tiff = new List<byte> { (byte)'I', (byte)'I', 42, 0, 8, 0, 0, 0, 1, 0, 0x12, 0x01, 3, 0, 1, 0, 0, 0 };
        tiff.AddRange(BitConverter.GetBytes(orientation));
        tiff.AddRange([0, 0, 0, 0, 0, 0]);
        tiff.AddRange(Encoding.ASCII.GetBytes(gps));
        return [.. "Exif\0\0"u8.ToArray(), .. tiff];
    }

    private static byte[] Segment(byte marker, byte[] payload)
    {
        var length = (ushort)(payload.Length + 2);
        return [0xFF, marker, (byte)(length >> 8), (byte)length, .. payload];
    }

    private static byte[] Jpeg(byte[] exif) =>
    [
        0xFF, 0xD8,
        .. Segment(0xE1, exif),
        .. Segment(0xC0, [8, 0, 30, 0, 40, 1, 1, 0x11, 0]),
        .. Segment(0xDA, [1, 1, 0, 0, 63, 0]),
        0x12, 0x34, 0x56,
        0xFF, 0xD9,
    ];
}
