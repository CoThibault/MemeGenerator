using MemeGenerator.Client;
using Microsoft.AspNetCore.Components.Forms;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using Xunit;

namespace MemeGenerator.UnitTests;

public sealed class StudioViewModelTests : IDisposable
{
    private readonly IStudioService _service = Substitute.For<IStudioService>();
    private readonly StudioViewModel _sut;

    public StudioViewModelTests()
    {
        _sut = new(_service);
    }

    [Fact]
    public async Task SaveAsync_PreservesInput_When_ServerRejectsDefinition()
    {
        // Arrange
        _sut.Create(); _sut.Name = "Unfinished idea"; _sut.AddZone();
        _service.SaveAsync(Arg.Any<ClientTemplateModel>(), Arg.Any<UploadModel?>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new ClientOperationException("invalid_zone"));
        // Act
        await _sut.SaveAsync();
        // Assert
        Assert.Equal(("editor", "Unfinished idea", 1, "invalid_zone", false), (_sut.Mode, _sut.Name, _sut.Zones.Length, _sut.Error, _sut.Busy));
    }

    [Fact]
    public async Task DeleteAsync_DoesNotDelete_When_ConfirmationIsMissing()
    {
        // Arrange
        _sut.Create();
        // Act
        await _sut.DeleteAsync();
        // Assert
        await _service.DidNotReceive().DeleteAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task UploadAsync_ResetsZones_When_ReplacementImageIsAccepted()
    {
        // Arrange
        var file = Substitute.For<IBrowserFile>();
        _sut.Create(); _sut.AddZone(); _sut.AddZone();
        _service.ReadImageAsync(file, Arg.Any<CancellationToken>()).Returns(new UploadModel(new byte[] { 1 }, "image.png", "data:image/png;base64,AQ=="));
        // Act
        await _sut.UploadAsync(file);
        // Assert
        Assert.Single(_sut.Zones);
    }

    [Fact]
    public async Task ExportAsync_ReportsClipboardFailure_When_BrowserRejectsCopy()
    {
        // Arrange
        _service.ExportAsync(true).Returns(false);
        // Act
        await _sut.ExportAsync(true);
        // Assert
        Assert.Equal("clipboard", _sut.Error);
    }

    [Fact]
    public async Task BrowseAsync_ReportsConnectionFailure_When_ApiIsUnavailable()
    {
        // Arrange
        _service.ListAsync("", 1, Arg.Any<CancellationToken>()).ThrowsAsync(new HttpRequestException());
        // Act
        await _sut.BrowseAsync();
        // Assert
        Assert.Equal("connection", _sut.Error);
    }

    public void Dispose()
    {
        _sut.Dispose();
    }
}
