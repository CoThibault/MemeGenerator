using MemeGenerator.Core;
using NSubstitute;
using Xunit;

namespace MemeGenerator.UnitTests;

public sealed class TemplateServiceTests
{
    private readonly ITemplateValidator _validator;
    private readonly IImageNormalizer _normalizer;
    private readonly ITemplateRepository _repository;
    private readonly IImageStore _images;
    private readonly TemplateService _sut;
    private readonly TemplateInputModel _input;
    private readonly byte[] _bytes;
    private readonly ImageModel _image;

    public TemplateServiceTests()
    {
        _validator = Substitute.For<ITemplateValidator>();
        _normalizer = Substitute.For<IImageNormalizer>();
        _repository = Substitute.For<ITemplateRepository>();
        _images = Substitute.For<IImageStore>();
        _sut = new(_validator, _normalizer, _repository, _images);
        _input = new("Template", new[] { new ZoneModel("Caption", 0, 0, 1, 0.4) });
        _validator.Validate(_input).Returns((string?)null);
        _bytes = new byte[] { 1, 2, 3 };
        _image = new(_bytes, 500, 300);
        _normalizer.Normalize(_bytes).Returns(new Outcome<ImageModel>(_image, null));
        _repository.LockAsync(Arg.Any<CancellationToken>()).Returns(Substitute.For<IAsyncDisposable>());
    }

    [Fact]
    public async Task SaveAsync_ReturnsExactConfirmedModel_When_PersistenceSucceeds()
    {
        // Arrange
        var expected = new TemplateModel(Guid.NewGuid(), "Saved", "key.png", 500, 300, _input.Zones);
        _repository.SaveAsync(Arg.Any<TemplateModel>(), CancellationToken.None).Returns(expected);
        // Act
        var result = await _sut.SaveAsync(null, _input, _bytes, CancellationToken.None).ConfigureAwait(true);
        // Assert
        Assert.Same(expected, result.Value);
    }

    [Fact]
    public async Task SaveAsync_DoesNotUpload_When_DefinitionIsInvalid()
    {
        // Arrange
        _validator.Validate(_input).Returns("invalid_name");
        // Act
        await _sut.SaveAsync(null, _input, _bytes, CancellationToken.None).ConfigureAwait(true);
        // Assert
        await _images.DidNotReceive().PutAsync(Arg.Any<string>(), Arg.Any<ImageModel>(), Arg.Any<CancellationToken>()).ConfigureAwait(true);
    }

    [Fact]
    public async Task SaveAsync_ReturnsImageError_When_DecoderRejectsInput()
    {
        // Arrange
        _normalizer.Normalize(_bytes).Returns(new Outcome<ImageModel>(null, "image_format"));
        // Act
        var result = await _sut.SaveAsync(null, _input, _bytes, CancellationToken.None).ConfigureAwait(true);
        // Assert
        Assert.Equal("image_format", result.Error);
    }

    [Fact]
    public async Task SaveAsync_ReturnsMissingImage_When_CreatingWithoutImage()
    {
        // Arrange
        // Act
        var result = await _sut.SaveAsync(null, _input, null, CancellationToken.None).ConfigureAwait(true);
        // Assert
        Assert.Equal("image_required", result.Error);
    }

    [Fact]
    public async Task SaveAsync_ReturnsNotFound_When_UpdatingMissingTemplate()
    {
        // Arrange
        var id = Guid.NewGuid();
        // Act
        var result = await _sut.SaveAsync(id, _input, null, CancellationToken.None).ConfigureAwait(true);
        // Assert
        Assert.Equal("not_found", result.Error);
    }

    [Fact]
    public async Task SaveAsync_PreservesObject_When_CommitResponseIsAmbiguous()
    {
        // Arrange
        _repository.SaveAsync(Arg.Any<TemplateModel>(), Arg.Any<CancellationToken>()).Returns<TemplateModel>(_ => throw new IOException("Lost response"));
        // Act
        try { await _sut.SaveAsync(null, _input, _bytes, CancellationToken.None).ConfigureAwait(true); }
        catch (IOException) { }
        // Assert
        await _images.DidNotReceive().DeleteAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).ConfigureAwait(true);
    }

    [Fact]
    public async Task SaveAsync_ThrowsCancellation_When_CanceledBeforeEntry()
    {
        // Arrange
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        // Act
        var action = () => _sut.SaveAsync(null, _input, _bytes, cancellation.Token);
        // Assert
        await Assert.ThrowsAsync<OperationCanceledException>(action).ConfigureAwait(true);
    }

    [Fact]
    public async Task CleanupAsync_DeletesOnlySelectedOrphan_When_RepositoryFindsOne()
    {
        // Arrange
        _repository.FindOrphansAsync(CancellationToken.None).Returns(new[] { "orphan.png" });
        // Act
        await _sut.CleanupAsync(CancellationToken.None).ConfigureAwait(true);
        // Assert
        await _images.Received(1).DeleteAsync("orphan.png", CancellationToken.None).ConfigureAwait(true);
    }
}


