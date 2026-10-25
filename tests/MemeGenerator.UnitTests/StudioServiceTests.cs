using MemeGenerator.Client;
using Microsoft.AspNetCore.Components.Forms;
using NSubstitute;
using Xunit;

namespace MemeGenerator.UnitTests;

public sealed class StudioServiceTests
{
    private readonly IStudioBrowser _browser = Substitute.For<IStudioBrowser>();
    private readonly StudioService _sut;
    private readonly IBrowserFile _file = Substitute.For<IBrowserFile>();

    public StudioServiceTests()
    {
        _sut = new(Substitute.For<ITemplateApiClient>(), _browser);
        _file.Size.Returns(3);
        _file.OpenReadStream(Arg.Any<long>(), Arg.Any<CancellationToken>()).Returns(_ => new MemoryStream(new byte[] { 1, 2, 3 }));
    }

    [Fact]
    public async Task ReadImageAsync_ReturnsNormalizedBytes_When_BrowserAcceptsImage()
    {
        // Arrange
        _browser.NormalizeAsync(Arg.Any<byte[]>(), Arg.Any<CancellationToken>()).Returns(new NormalizedUpload("data:image/png;base64,BAUG", null));
        // Act
        var result = await _sut.ReadImageAsync(_file, CancellationToken.None);
        // Assert
        Assert.Equal(new byte[] { 4, 5, 6 }, result.Bytes);
    }

    [Fact]
    public async Task ReadImageAsync_ReportsValidationFailure_When_BrowserRejectsImage()
    {
        // Arrange
        _browser.NormalizeAsync(Arg.Any<byte[]>(), Arg.Any<CancellationToken>()).Returns(new NormalizedUpload(null, "image_animated"));
        // Act
        var error = await Assert.ThrowsAsync<ClientOperationException>(() => _sut.ReadImageAsync(_file, CancellationToken.None));
        // Assert
        Assert.Equal("image_animated", error.Code);
    }

    [Fact]
    public async Task ReadImageAsync_SkipsBrowser_When_FileExceedsLimit()
    {
        // Arrange
        _file.Size.Returns(10 * 1024 * 1024 + 1);
        // Act
        await Assert.ThrowsAsync<ClientOperationException>(() => _sut.ReadImageAsync(_file, CancellationToken.None));
        // Assert
        await _browser.DidNotReceive().NormalizeAsync(Arg.Any<byte[]>(), Arg.Any<CancellationToken>());
    }
}
