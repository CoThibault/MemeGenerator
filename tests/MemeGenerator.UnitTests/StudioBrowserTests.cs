using MemeGenerator.Client;
using Microsoft.JSInterop;
using NSubstitute;
using Xunit;

namespace MemeGenerator.UnitTests;

public sealed class StudioBrowserTests : IDisposable
{
    private readonly IJSRuntime _javascript = Substitute.For<IJSRuntime>();
    private readonly IStudioCanvasEvents _events = Substitute.For<IStudioCanvasEvents>();
    private readonly StudioBrowser _sut;
    private object? _callback;

    public StudioBrowserTests()
    {
        _sut = new(_javascript);
        _javascript.InvokeAsync<object?>("meme.render", Arg.Any<CancellationToken>(), Arg.Any<object?[]>())
            .Returns(call =>
            {
                var reference = call.ArgAt<object?[]>(2)[4]!;
                _callback = reference.GetType().GetProperty("Value")!.GetValue(reference);
                return new ValueTask<object?>((object?)null);
            });
    }

    [Fact]
    public async Task RenderAsync_ForwardsPointerGeometry_When_BrowserCompletesInteraction()
    {
        // Arrange
        await _sut.RenderAsync("image.png", Array.Empty<ZoneAdapter>(), true, 0, _events);
        // Act
        _callback!.GetType().GetMethod("SetZone")!.Invoke(_callback, new object[] { 2, 0.1, 0.2, 0.3, 0.4 });
        // Assert
        _events.Received().SetZone(2, 0.1, 0.2, 0.3, 0.4);
    }

    [Fact]
    public async Task RenderAsync_ReportsImageFailure_When_CanvasThrows()
    {
        // Arrange
        _javascript.InvokeAsync<object?>("meme.render", Arg.Any<CancellationToken>(), Arg.Any<object?[]>())
            .Returns(_ => ValueTask.FromException<object?>(new JSException("decode failed")));
        // Act
        var error = await Assert.ThrowsAsync<ClientOperationException>(() => _sut.RenderAsync("image.png", Array.Empty<ZoneAdapter>(), false, 0, _events));
        // Assert
        Assert.Equal("image_format", error.Code);
    }

    [Fact]
    public async Task InitializeAsync_ReportsConnectionFailure_When_BrowserThrows()
    {
        // Arrange
        _javascript.InvokeAsync<string[]>("meme.initialize", Arg.Any<CancellationToken>(), Arg.Any<object?[]>())
            .Returns(_ => ValueTask.FromException<string[]>(new JSException("unavailable")));
        // Act
        var error = await Assert.ThrowsAsync<ClientOperationException>(() => _sut.InitializeAsync());
        // Assert
        Assert.Equal("connection", error.Code);
    }

    [Fact]
    public async Task NormalizeAsync_PreservesCancellation_When_RuntimeCancels()
    {
        // Arrange
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        _javascript.InvokeAsync<NormalizedUpload>("meme.normalizeUpload", cancellation.Token, Arg.Any<object?[]>())
            .Returns(_ => ValueTask.FromCanceled<NormalizedUpload>(cancellation.Token));
        // Act
        var error = await Assert.ThrowsAnyAsync<OperationCanceledException>(() => _sut.NormalizeAsync(new byte[] { 1 }, cancellation.Token));
        // Assert
        Assert.Equal(cancellation.Token, error.CancellationToken);
    }

    [Fact]
    public async Task Dispose_DetachesRecipient_When_CanvasWasRendered()
    {
        // Arrange
        await _sut.RenderAsync("image.png", Array.Empty<ZoneAdapter>(), true, 0, _events);
        var callback = _callback!;
        // Act
        _sut.Dispose();
        // Assert
        Assert.Null(callback.GetType().GetProperty("Handler")!.GetValue(callback));
    }

    public void Dispose()
    {
        _sut.Dispose();
    }
}
