using Microsoft.AspNetCore.Components.Forms;
using Microsoft.JSInterop;

namespace MemeGenerator.Client;

/// <summary>Coordinates catalogue, upload and browser rendering actions.</summary>
public interface IStudioService
{
    /// <summary>Searches the shared catalogue.</summary>
    /// <param name="search">Template name query.</param>
    /// <param name="page">One-based page.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Application models and the total matching count.</returns>
    Task<ClientPageModel> ListAsync(string search, int page, CancellationToken cancellationToken);
    /// <summary>Saves a definition and optional replacement image.</summary>
    /// <param name="model">Requested definition.</param>
    /// <param name="upload">Optional replacement image.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The confirmed template.</returns>
    /// <exception cref="ClientOperationException">The API rejects the request.</exception>
    Task<ClientTemplateModel> SaveAsync(ClientTemplateModel model, UploadModel? upload, CancellationToken cancellationToken);
    /// <summary>Deletes a shared template after presentation-level confirmation.</summary>
    /// <param name="id">Template identity.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Confirmed deletion completion.</returns>
    Task DeleteAsync(Guid id, CancellationToken cancellationToken);
    /// <summary>Reads a bounded browser-selected image without uploading it.</summary>
    /// <param name="file">Selected file.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Image bytes and a local preview URL.</returns>
    /// <exception cref="ClientOperationException">The file exceeds the upload limit.</exception>
    Task<UploadModel> ReadImageAsync(IBrowserFile file, CancellationToken cancellationToken);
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
public sealed class StudioService : IStudioService
{
    private readonly ITemplateApiClient _api;
    private readonly IJSRuntime _javascript;
    /// <summary>Creates a frontend action coordinator.</summary>
    /// <param name="api">Dedicated HTTP client.</param>
    /// <param name="javascript">Browser rendering boundary.</param>
    public StudioService(ITemplateApiClient api, IJSRuntime javascript) { _api = api; _javascript = javascript; }
    /// <inheritdoc />
    public async Task<ClientPageModel> ListAsync(string search, int page, CancellationToken cancellationToken) => await _api.ListAsync(search, page, cancellationToken).ConfigureAwait(false);
    /// <inheritdoc />
    public async Task<ClientTemplateModel> SaveAsync(ClientTemplateModel model, UploadModel? upload, CancellationToken cancellationToken) => await _api.SaveAsync(model, upload, cancellationToken).ConfigureAwait(false);
    /// <inheritdoc />
    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken) => await _api.DeleteAsync(id, cancellationToken).ConfigureAwait(false);
    /// <inheritdoc />
    public async Task<UploadModel> ReadImageAsync(IBrowserFile file, CancellationToken cancellationToken)
    {
        if (file.Size > 10 * 1024 * 1024) throw new ClientOperationException("image_size");
        using var buffer = new MemoryStream();
        await using var stream = file.OpenReadStream(10 * 1024 * 1024, cancellationToken);
        await stream.CopyToAsync(buffer, cancellationToken).ConfigureAwait(false);
        var result = await _javascript.InvokeAsync<NormalizedUpload>("meme.normalizeUpload", cancellationToken, buffer.ToArray()).ConfigureAwait(false);
        if (result.Error is not null) throw new ClientOperationException(result.Error);
        var encoded = result.DataUrl!;
        var bytes = Convert.FromBase64String(encoded[(encoded.IndexOf(',') + 1)..]);
        return new(bytes, "template.png", encoded);
    }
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
