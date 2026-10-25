using System.Buffers.Binary;
using System.IO.Compression;
using System.IO.Hashing;
using MemeGenerator.Core;
using StbImageSharp;

namespace MemeGenerator.Storage;

/// <summary>Configures bounded normalized PNG uploads.</summary>
public sealed class ImageLimits
{
    public int MaxBytes { get; set; } = 10 * 1024 * 1024;

    public int MaxPixels { get; set; } = 20_000_000;

    public int MaxEdge { get; set; } = 500;
}

/// <inheritdoc />
public sealed class PngImageNormalizer : IImageNormalizer
{
    private readonly ImageLimits _limits;

    private static readonly byte[] Signature = { 137, 80, 78, 71, 13, 10, 26, 10 };

    /// <summary>Creates a validator for browser-normalized PNG input.</summary>
    /// <param name="limits">Configured size and dimension limits.</param>
    public PngImageNormalizer(ImageLimits limits)
    {
        _limits = limits;
    }

    /// <inheritdoc />
    public Outcome<ImageModel> Normalize(byte[] bytes)
    {
        if (bytes.Length == 0 || bytes.Length > _limits.MaxBytes) return new(null, "image_size");
        var error = ValidateChunks(bytes);
        if (error is not null) return new(null, error);
        var width = BinaryPrimitives.ReadUInt32BigEndian(bytes.AsSpan(16, 4));
        var height = BinaryPrimitives.ReadUInt32BigEndian(bytes.AsSpan(20, 4));
        if (width == 0 || height == 0 || width > _limits.MaxEdge || height > _limits.MaxEdge || (ulong)width * height > (ulong)_limits.MaxPixels)
            return new(null, "image_size");
        ImageResult decoded;
        try { decoded = ImageResult.FromMemory(bytes, ColorComponents.RedGreenBlueAlpha); }
        catch (InvalidOperationException) { return new(null, "image_format"); }
        if (decoded.Width != width || decoded.Height != height) return new(null, "image_format");
        return new(new(Encode(decoded.Data, decoded.Width, decoded.Height), decoded.Width, decoded.Height), null);
    }

    /// <summary>Checks PNG chunk boundaries, checksums and absence of animation before decoding.</summary>
    /// <param name="bytes">Untrusted PNG input.</param>
    /// <returns>A stable validation code, or null.</returns>
    private static string? ValidateChunks(byte[] bytes)
    {
        if (bytes.Length < 45 || !bytes.AsSpan(0, 8).SequenceEqual(Signature)) return "image_format";
        var offset = 8;
        var sawData = false;
        while (offset <= bytes.Length - 12)
        {
            var length = BinaryPrimitives.ReadUInt32BigEndian(bytes.AsSpan(offset, 4));
            if (length > bytes.Length - offset - 12) return "image_format";
            var type = bytes.AsSpan(offset + 4, 4);
            if (offset == 8 && (!type.SequenceEqual("IHDR"u8) || length != 13)) return "image_format";
            if (offset != 8 && type.SequenceEqual("IHDR"u8)) return "image_format";
            if (type.SequenceEqual("acTL"u8)) return "image_animated";
            var expected = BinaryPrimitives.ReadUInt32BigEndian(bytes.AsSpan(offset + 8 + (int)length, 4));
            if (Crc32.HashToUInt32(bytes.AsSpan(offset + 4, (int)length + 4)) != expected) return "image_format";
            offset += (int)length + 12;
            if (type.SequenceEqual("IDAT"u8)) sawData = true;
            if (type.SequenceEqual("IEND"u8)) return length == 0 && sawData && offset == bytes.Length ? null : "image_format";
        }
        return "image_format";
    }

    /// <summary>Writes a canonical metadata-free RGBA PNG using the .NET zlib implementation.</summary>
    /// <param name="pixels">Decoded RGBA pixels.</param>
    /// <param name="width">Pixel width.</param>
    /// <param name="height">Pixel height.</param>
    /// <returns>Encoded static PNG bytes.</returns>
    private static byte[] Encode(byte[] pixels, int width, int height)
    {
        using var output = new MemoryStream();
        output.Write(Signature);
        var header = new byte[13];
        BinaryPrimitives.WriteInt32BigEndian(header, width);
        BinaryPrimitives.WriteInt32BigEndian(header.AsSpan(4), height);
        header[8] = 8; header[9] = 6;
        WriteChunk(output, "IHDR"u8, header);
        using var compressed = new MemoryStream();
        using (var zlib = new ZLibStream(compressed, CompressionLevel.Optimal, leaveOpen: true))
        {
            for (var row = 0; row < height; row++)
            {
                zlib.WriteByte(0);
                zlib.Write(pixels, row * width * 4, width * 4);
            }
        }
        WriteChunk(output, "IDAT"u8, compressed.ToArray());
        WriteChunk(output, "IEND"u8, ReadOnlySpan<byte>.Empty);
        return output.ToArray();
    }

    /// <summary>Writes a PNG chunk with a standard CRC-32.</summary>
    /// <param name="output">Destination stream.</param>
    /// <param name="type">Four-byte chunk type.</param>
    /// <param name="data">Chunk payload.</param>
    private static void WriteChunk(Stream output, ReadOnlySpan<byte> type, ReadOnlySpan<byte> data)
    {
        Span<byte> number = stackalloc byte[4];
        BinaryPrimitives.WriteInt32BigEndian(number, data.Length);
        output.Write(number); output.Write(type); output.Write(data);
        var crc = new Crc32(); crc.Append(type); crc.Append(data);
        BinaryPrimitives.WriteUInt32BigEndian(number, crc.GetCurrentHashAsUInt32());
        output.Write(number);
    }
}
