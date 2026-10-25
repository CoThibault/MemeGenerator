using System.Net.Http.Json;
using System.Text.Json;
using MemeGenerator.Contracts;

namespace MemeGenerator.Client;

/// <summary>Owns HTTP transport and API contract mapping.</summary>
internal interface ITemplateApiClient
{
    /// <summary>Reads a catalogue page.</summary>
    /// <param name="search">Name query.</param>
    /// <param name="page">One-based page.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Client application models.</returns>
    Task<ClientPageModel> ListAsync(string search, int page, CancellationToken cancellationToken);

    /// <summary>Writes a template definition and optional image.</summary>
    /// <param name="model">Requested template.</param>
    /// <param name="upload">Optional new image.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Confirmed template.</returns>
    Task<ClientTemplateModel> SaveAsync(ClientTemplateModel model, UploadModel? upload, CancellationToken cancellationToken);

    /// <summary>Deletes a template.</summary>
    /// <param name="id">Template identity.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Completion of deletion.</returns>
    Task DeleteAsync(Guid id, CancellationToken cancellationToken);
}

/// <inheritdoc />
internal sealed class TemplateApiClient : ITemplateApiClient
{
    private readonly HttpClient _http;

    /// <summary>Creates the dedicated API transport.</summary>
    /// <param name="http">Same-origin HTTP client.</param>
    public TemplateApiClient(HttpClient http)
    {
        _http = http;
    }

    /// <inheritdoc />
    public async Task<ClientPageModel> ListAsync(string search, int page, CancellationToken cancellationToken)
    {
        using var response = await _http.GetAsync($"api/templates?search={Uri.EscapeDataString(search)}&page={page}", cancellationToken).ConfigureAwait(false);
        await EnsureAsync(response, cancellationToken).ConfigureAwait(false);
        var dto = (await response.Content.ReadFromJsonAsync<TemplatePageDto>(cancellationToken).ConfigureAwait(false))!;
        return new(dto.Items.Select(ToModelFromDto).ToArray(), dto.Total);
    }

    /// <inheritdoc />
    public async Task<ClientTemplateModel> SaveAsync(ClientTemplateModel model, UploadModel? upload, CancellationToken cancellationToken)
    {
        using var form = new MultipartFormDataContent();
        var dto = new TemplateInputDto(model.Name, model.Zones.Select(z => new ZoneDto(z.Label, z.X, z.Y, z.Width, z.Height)).ToArray());
        form.Add(new StringContent(JsonSerializer.Serialize(dto)), "metadata");
        if (upload is not null) form.Add(new ByteArrayContent(upload.Bytes), "image", upload.Name);
        using var request = new HttpRequestMessage(model.Id == Guid.Empty ? HttpMethod.Post : HttpMethod.Put,
            model.Id == Guid.Empty ? "api/templates" : $"api/templates/{model.Id}") { Content = form };
        using var response = await _http.SendAsync(request, cancellationToken).ConfigureAwait(false);
        await EnsureAsync(response, cancellationToken).ConfigureAwait(false);
        return ToModelFromDto((await response.Content.ReadFromJsonAsync<TemplateDto>(cancellationToken).ConfigureAwait(false))!);
    }

    /// <inheritdoc />
    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        using var response = await _http.DeleteAsync($"api/templates/{id}", cancellationToken).ConfigureAwait(false);
        await EnsureAsync(response, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Converts public transport data to client application data.</summary>
    /// <param name="dto">Public template.</param>
    /// <returns>The client model.</returns>
    private static ClientTemplateModel ToModelFromDto(TemplateDto dto)
    {
        return new(dto.Id, dto.Name, dto.ImageUrl, dto.Width, dto.Height,
            dto.Zones.Select(z => new ClientZoneModel(z.Label, z.X, z.Y, z.Width, z.Height)).ToArray());
    }

    /// <summary>Converts functional API errors to stable client failures.</summary>
    /// <param name="response">HTTP response.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Completion when successful.</returns>
    /// <exception cref="ClientOperationException">The API rejected the operation.</exception>
    private static async Task EnsureAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        if (response.IsSuccessStatusCode) return;
        try
        {
            var error = await response.Content.ReadFromJsonAsync<JsonElement>(cancellationToken).ConfigureAwait(false);
            throw new ClientOperationException(error.TryGetProperty("code", out var code) ? code.GetString()! : "unexpected",
                error.TryGetProperty("reference", out var reference) ? reference.GetString() : null);
        }
        catch (JsonException) { throw new ClientOperationException("unexpected"); }
    }
}
