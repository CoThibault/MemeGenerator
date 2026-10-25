using Microsoft.JSInterop;

namespace MemeGenerator.Client;

/// <summary>Provides native browser image, canvas and preference operations.</summary>
public interface IStudioBrowser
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
    Task RenderAsync(string imageUrl, ZoneAdapter[] zones, bool editing, int selected, DotNetObjectReference<StudioViewModel> callback);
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
public sealed class StudioBrowser : IStudioBrowser
{
    private readonly IJSRuntime _javascript;

    /// <summary>Creates the native browser boundary.</summary>
    /// <param name="javascript">Browser interop runtime.</param>
    public StudioBrowser(IJSRuntime javascript) => _javascript = javascript;

    /// <inheritdoc />
    public async Task<NormalizedUpload> NormalizeAsync(byte[] bytes, CancellationToken cancellationToken) =>
        await _javascript.InvokeAsync<NormalizedUpload>("meme.normalizeUpload", cancellationToken, bytes).ConfigureAwait(false);
    /// <inheritdoc />
    public async Task<string[]> InitializeAsync() => await _javascript.InvokeAsync<string[]>("meme.initialize").ConfigureAwait(false);
    /// <inheritdoc />
    public async Task RenderAsync(string imageUrl, ZoneAdapter[] zones, bool editing, int selected, DotNetObjectReference<StudioViewModel> callback) =>
        await _javascript.InvokeVoidAsync("meme.render", imageUrl, zones, editing, selected, callback).ConfigureAwait(false);
    /// <inheritdoc />
    public async Task<bool> ExportAsync(bool copy) => await _javascript.InvokeAsync<bool>(copy ? "meme.copy" : "meme.download").ConfigureAwait(false);
    /// <inheritdoc />
    public async Task SetPreferenceAsync(string key, string value) => await _javascript.InvokeVoidAsync("meme.preference", key, value).ConfigureAwait(false);
}

/// <summary>Transfers a browser-normalized PNG or a stable validation error.</summary>
/// <param name="DataUrl">The normalized PNG data URL.</param>
/// <param name="Error">The validation error code.</param>
public sealed record NormalizedUpload(string? DataUrl, string? Error);

