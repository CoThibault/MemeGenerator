using MemeGenerator.Core;
using SkiaSharp;

namespace MemeGenerator.Storage;

/// <summary>Configures limits before allocating decoded image buffers.</summary>
public sealed class ImageLimits
{
    public int MaxBytes { get; set; } = 10 * 1024 * 1024;
    public int MaxPixels { get; set; } = 20_000_000;
    public int MaxEdge { get; set; } = 500;
}

/// <inheritdoc />
public sealed class SkiaImageNormalizer : IImageNormalizer
{
    private readonly ImageLimits _limits;
    /// <summary>Creates a bounded image decoder.</summary>
    /// <param name="limits">Validated image limits.</param>
    public SkiaImageNormalizer(ImageLimits limits) => _limits = limits;

    /// <inheritdoc />
    public Outcome<ImageModel> Normalize(byte[] bytes)
    {
        if (bytes.Length == 0 || bytes.Length > _limits.MaxBytes) return new(null, "image_size");
        using var data = SKData.CreateCopy(bytes);
        using var codec = SKCodec.Create(data);
        if (codec is null || codec.EncodedFormat is not (SKEncodedImageFormat.Jpeg or SKEncodedImageFormat.Png or SKEncodedImageFormat.Webp))
            return new(null, "image_format");
        if (codec.FrameCount > 1) return new(null, "image_animated");
        if (codec.Info.Width < 1 || codec.Info.Height < 1 || (long)codec.Info.Width * codec.Info.Height > _limits.MaxPixels)
            return new(null, "image_size");
        using var decoded = new SKBitmap(codec.Info.Width, codec.Info.Height, SKColorType.Rgba8888, SKAlphaType.Premul);
        if (codec.GetPixels(decoded.Info, decoded.GetPixels()) != SKCodecResult.Success) return new(null, "image_format");
        var rotated = codec.EncodedOrigin is SKEncodedOrigin.LeftTop or SKEncodedOrigin.RightTop or SKEncodedOrigin.RightBottom or SKEncodedOrigin.LeftBottom;
        var width = rotated ? decoded.Height : decoded.Width;
        var height = rotated ? decoded.Width : decoded.Height;
        var scale = Math.Min(1d, (double)_limits.MaxEdge / Math.Max(width, height));
        var targetWidth = Math.Max(1, (int)Math.Round(width * scale));
        var targetHeight = Math.Max(1, (int)Math.Round(height * scale));
        using var output = new SKBitmap(targetWidth, targetHeight);
        using var canvas = new SKCanvas(output);
        canvas.Clear(SKColors.Transparent);
        canvas.Scale((float)scale);
        switch (codec.EncodedOrigin)
        {
            case SKEncodedOrigin.TopRight: canvas.Translate(width, 0); canvas.Scale(-1, 1); break;
            case SKEncodedOrigin.BottomRight: canvas.Translate(width, height); canvas.RotateDegrees(180); break;
            case SKEncodedOrigin.BottomLeft: canvas.Translate(0, height); canvas.Scale(1, -1); break;
            case SKEncodedOrigin.LeftTop: canvas.RotateDegrees(90); canvas.Scale(1, -1); break;
            case SKEncodedOrigin.RightTop: canvas.Translate(width, 0); canvas.RotateDegrees(90); break;
            case SKEncodedOrigin.RightBottom: canvas.Translate(width, height); canvas.RotateDegrees(90); canvas.Scale(-1, 1); break;
            case SKEncodedOrigin.LeftBottom: canvas.Translate(0, height); canvas.RotateDegrees(-90); break;
        }
        using var image = SKImage.FromBitmap(decoded);
        canvas.DrawImage(image, new SKRect(0, 0, decoded.Width, decoded.Height), new SKSamplingOptions(SKFilterMode.Linear));
        using var png = output.Encode(SKEncodedImageFormat.Png, 100);
        return new(new(png.ToArray(), targetWidth, targetHeight), null);
    }
}
