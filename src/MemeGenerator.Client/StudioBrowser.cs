using Microsoft.JSInterop;

namespace MemeGenerator.Client;

/// <summary>Provides native browser image, canvas and preference operations.</summary>
internal interface IStudioBrowser
{
    /// <summary>Normalizes selected image bytes to a bounded PNG preview.</summary>
    /// <param name="bytes">Original encoded image.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Normalized image or validation error.</returns>
    Task<NormalizedUpload> NormalizeAsync(byte[] bytes, CancellationToken cancellationToken);

    /// <summary>Loads browser preferences and detects local Impact availability.</summary>
    /// <returns>Language, theme and font availability.</returns>
    Task<string[]> InitializeAsync();

    /// <summary>Draws the current image with editing handles or fitted text.</summary>
    /// <param name="imageUrl">Same-origin or local image.</param>
    /// <param name="zones">Editable presentation state.</param>
    /// <param name="editing">Whether to draw handles.</param>
    /// <param name="selected">Selected zone index.</param>
    /// <param name="callback">Pointer interaction callback.</param>
    /// <returns>Canvas render completion.</returns>
    Task RenderAsync(string imageUrl, ZoneAdapter[] zones, bool editing, int selected, IStudioCanvasEvents callback);

    /// <summary>Copies or downloads the generated canvas PNG.</summary>
    /// <param name="copy">Whether to use the clipboard.</param>
    /// <returns>Whether the browser accepted the export.</returns>
    Task<bool> ExportAsync(bool copy);

    /// <summary>Persists and applies a browser preference.</summary>
    /// <param name="key">Language or theme preference.</param>
    /// <param name="value">The supported preference value.</param>
    /// <returns>Preference update completion.</returns>
    Task SetPreferenceAsync(string key, string value);
}

/// <inheritdoc />
internal sealed class StudioBrowser : IStudioBrowser, IDisposable
{
    private readonly IJSRuntime _javascript;
    private readonly CanvasCallback _callback = new();
    private readonly DotNetObjectReference<CanvasCallback> _reference;

    /// <summary>Creates the native browser boundary.</summary>
    /// <param name="javascript">Browser interop runtime.</param>
    public StudioBrowser(IJSRuntime javascript)
    {
        _javascript = javascript;
        _reference = DotNetObjectReference.Create(_callback);
    }

    /// <inheritdoc />
    public async Task<NormalizedUpload> NormalizeAsync(byte[] bytes, CancellationToken cancellationToken)
    {
        return await InvokeAsync<NormalizedUpload>("meme.normalizeUpload", "connection", cancellationToken, bytes).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<string[]> InitializeAsync()
    {
        return await InvokeAsync<string[]>("meme.initialize", "connection", CancellationToken.None).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task RenderAsync(string imageUrl, ZoneAdapter[] zones, bool editing, int selected, IStudioCanvasEvents callback)
    {
        _callback.Handler = callback;
        await InvokeAsync<object?>("meme.render", "image_format", CancellationToken.None, imageUrl, zones, editing, selected, _reference).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<bool> ExportAsync(bool copy)
    {
        return await InvokeAsync<bool>(copy ? "meme.copy" : "meme.download", "connection", CancellationToken.None).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task SetPreferenceAsync(string key, string value)
    {
        await InvokeAsync<object?>("meme.preference", "connection", CancellationToken.None, key, value).ConfigureAwait(false);
    }

    /// <summary>Invokes a browser operation and translates interop failures at the boundary.</summary>
    /// <typeparam name="T">Result type.</typeparam>
    /// <param name="identifier">JavaScript function.</param>
    /// <param name="errorCode">Application failure code.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <param name="arguments">Browser arguments.</param>
    /// <returns>Browser result.</returns>
    /// <exception cref="ClientOperationException">The browser operation fails.</exception>
    private async Task<T> InvokeAsync<T>(string identifier, string errorCode, CancellationToken cancellationToken, params object?[] arguments)
    {
        try { return await _javascript.InvokeAsync<T>(identifier, cancellationToken, arguments).ConfigureAwait(false); }
        catch (JSException) { throw new ClientOperationException(errorCode); }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _callback.Handler = null;
        _reference.Dispose();
    }

    /// <summary>Adapts native canvas callbacks to presentation events.</summary>
    private sealed class CanvasCallback
    {
        /// <summary>Gets or sets the current canvas event recipient.</summary>
        public IStudioCanvasEvents? Handler { get; set; }

        /// <summary>Forwards completed pointer geometry to presentation state.</summary>
        /// <param name="index">Zone index.</param>
        /// <param name="x">Normalized left position.</param>
        /// <param name="y">Normalized top position.</param>
        /// <param name="width">Normalized width.</param>
        /// <param name="height">Normalized height.</param>
        [JSInvokable]
        public void SetZone(int index, double x, double y, double width, double height)
        {
            Handler?.SetZone(index, x, y, width, height);
        }
    }
}

/// <summary>Transfers a browser-normalized PNG or a stable validation error.</summary>
/// <param name="DataUrl">The normalized PNG data URL.</param>
/// <param name="Error">The validation error code.</param>
internal sealed record NormalizedUpload(string? DataUrl, string? Error);
