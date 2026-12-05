using System.Buffers.Binary;
using System.IO.Hashing;
using MemeGenerator.Storage;
using StbImageSharp;
using Xunit;

namespace MemeGenerator.UnitTests;

public sealed class PngImageNormalizerTests
{
    private readonly ImageLimits _limits = new();
    private readonly PngImageNormalizer _sut;
    private readonly byte[] _png = File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "coral.png"));

    public PngImageNormalizerTests()
    {
        _sut = new(_limits);
    }

    [Fact]
    public void Normalize_PreservesPixels_When_PngIsValid()
    {
        // Arrange
        var expected = ImageResult.FromMemory(_png, ColorComponents.RedGreenBlueAlpha);
        // Act
        var result = _sut.Normalize(_png);
        // Assert
        Assert.Equal(expected.Data, ImageResult.FromMemory(result.Value!.Bytes, ColorComponents.RedGreenBlueAlpha).Data);
    }

    [Fact]
    public void Normalize_ReturnsSizeError_When_EncodedBytesExceedLimit()
    {
        // Arrange
        _limits.MaxBytes = 2;
        // Act
        var result = _sut.Normalize(_png);
        // Assert
        Assert.Equal("image_size", result.Error);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(501)]
    [InlineData(int.MaxValue)]
    public void Normalize_ReturnsSizeError_When_HeaderDimensionsExceedBounds(int width)
    {
        // Arrange
        BinaryPrimitives.WriteInt32BigEndian(_png.AsSpan(16), width);
        BinaryPrimitives.WriteUInt32BigEndian(_png.AsSpan(29), Crc32.HashToUInt32(_png.AsSpan(12, 17)));
        // Act
        var result = _sut.Normalize(_png);
        // Assert
        Assert.Equal("image_size", result.Error);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(30)]
    [InlineData(50)]
    public void Normalize_ReturnsFormatError_When_InputIsTruncated(int length)
    {
        // Arrange
        var truncated = _png.Take(length).ToArray();
        // Act
        var result = _sut.Normalize(truncated);
        // Assert
        Assert.Equal("image_format", result.Error);
    }

    [Fact]
    public void Normalize_ReturnsFormatError_When_ChecksumIsInvalid()
    {
        // Arrange
        _png[29] ^= 1;
        // Act
        var result = _sut.Normalize(_png);
        // Assert
        Assert.Equal("image_format", result.Error);
    }

    [Fact]
    public void Normalize_ReturnsAnimationError_When_AnimationChunkIsPresent()
    {
        // Arrange
        var animated = _png.Take(33).Concat(new byte[] { 0, 0, 0, 0, 97, 99, 84, 76, 0, 0, 0, 0 }).Concat(_png.Skip(33)).ToArray();
        // Act
        var result = _sut.Normalize(animated);
        // Assert
        Assert.Equal("image_animated", result.Error);
    }
}
