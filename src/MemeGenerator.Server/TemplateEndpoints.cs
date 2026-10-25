using System.Text.Json;
using MemeGenerator.Contracts;
using MemeGenerator.Core;
using MemeGenerator.Storage;
using Microsoft.AspNetCore.Mvc;

namespace MemeGenerator.Server;

/// <summary>Binds template HTTP requests to application contracts.</summary>
internal static class TemplateEndpoints
{
    /// <summary>Registers the template API.</summary>
    /// <param name="app">Endpoint route builder.</param>
    public static void MapTemplates(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/templates", ListAsync);
        app.MapGet("/api/templates/{id:guid}", GetAsync);
        app.MapPost("/api/templates", CreateAsync).DisableAntiforgery();
        app.MapPut("/api/templates/{id:guid}", UpdateAsync).DisableAntiforgery();
        app.MapDelete("/api/templates/{id:guid}", DeleteAsync);
    }

    /// <summary>Lists a validated catalogue page.</summary>
    /// <param name="repository">Catalogue persistence abstraction.</param>
    /// <param name="search">Optional name substring.</param>
    /// <param name="page">One-based page.</param>
    /// <param name="cancellationToken">Request cancellation.</param>
    /// <returns>A bounded page or a functional error.</returns>
    private static async Task<IResult> ListAsync([FromServices] ITemplateRepository repository, [FromQuery] string? search, [FromQuery] int? page, CancellationToken cancellationToken)
    {
        if (search?.Length > 120 || page is < 1 or > 100000) return ApiErrors.Problem("invalid_request");
        var result = await repository.ListAsync(search ?? "", page ?? 1, cancellationToken).ConfigureAwait(false);
        return Results.Ok(new TemplatePageDto(result.Items.Select(TemplateMapper.ToDtoFromModel).ToArray(), result.Total));
    }

    /// <summary>Loads public template metadata.</summary>
    /// <param name="id">Template identity.</param>
    /// <param name="repository">Catalogue persistence abstraction.</param>
    /// <param name="cancellationToken">Request cancellation.</param>
    /// <returns>Metadata or not found.</returns>
    private static async Task<IResult> GetAsync([FromRoute] Guid id, [FromServices] ITemplateRepository repository, CancellationToken cancellationToken)
    {
        var model = await repository.GetAsync(id, cancellationToken).ConfigureAwait(false);
        return model is null ? ApiErrors.Problem("not_found", 404) : Results.Ok(TemplateMapper.ToDtoFromModel(model));
    }

    /// <summary>Creates a template from multipart metadata and image.</summary>
    /// <param name="request">HTTP upload boundary.</param>
    /// <param name="service">Mutation coordinator.</param>
    /// <param name="limits">Upload limits.</param>
    /// <param name="cancellationToken">Request cancellation.</param>
    /// <returns>Created metadata or a functional error.</returns>
    private static async Task<IResult> CreateAsync(HttpRequest request, [FromServices] ITemplateService service, [FromServices] ImageLimits limits, CancellationToken cancellationToken)
    {
        return await SaveAsync(null, request, service, limits, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Updates a definition and optionally replaces its image.</summary>
    /// <param name="id">Existing template identity.</param>
    /// <param name="request">HTTP upload boundary.</param>
    /// <param name="service">Mutation coordinator.</param>
    /// <param name="limits">Upload limits.</param>
    /// <param name="cancellationToken">Request cancellation.</param>
    /// <returns>Saved metadata or a functional error.</returns>
    private static async Task<IResult> UpdateAsync([FromRoute] Guid id, HttpRequest request, [FromServices] ITemplateService service, [FromServices] ImageLimits limits, CancellationToken cancellationToken)
    {
        return await SaveAsync(id, request, service, limits, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Parses bounded multipart input before entering the application chain.</summary>
    /// <param name="id">Existing identity or null.</param>
    /// <param name="request">Multipart request.</param>
    /// <param name="service">Application coordinator.</param>
    /// <param name="limits">Image limits.</param>
    /// <param name="cancellationToken">Request cancellation.</param>
    /// <returns>Mutation response.</returns>
    private static async Task<IResult> SaveAsync(Guid? id, HttpRequest request, ITemplateService service, ImageLimits limits, CancellationToken cancellationToken)
    {
        if (!request.HasFormContentType) return ApiErrors.Problem("invalid_request");
        var form = await request.ReadFormAsync(cancellationToken).ConfigureAwait(false);
        var metadata = form["metadata"].ToString();
        if (metadata.Length > 16000) return ApiErrors.Problem("invalid_request");
        var dto = JsonSerializer.Deserialize<TemplateInputDto>(metadata, new JsonSerializerOptions(JsonSerializerDefaults.Web));
        if (dto is null) return ApiErrors.Problem("invalid_request");
        byte[]? bytes = null;
        var upload = form.Files.GetFile("image");
        if (upload is not null)
        {
            if (upload.Length > limits.MaxBytes) return ApiErrors.Problem("image_size", 413);
            using var buffer = new MemoryStream();
            await upload.CopyToAsync(buffer, cancellationToken).ConfigureAwait(false);
            bytes = buffer.ToArray();
        }
        var outcome = await service.SaveAsync(id, TemplateMapper.ToModelFromDto(dto), bytes, cancellationToken).ConfigureAwait(false);
        if (outcome.Error is not null) return ApiErrors.Problem(outcome.Error, outcome.Error == "not_found" ? 404 : 400);
        var result = TemplateMapper.ToDtoFromModel(outcome.Value!);
        return id is null ? Results.Created($"/api/templates/{result.Id}", result) : Results.Ok(result);
    }

    /// <summary>Deletes template metadata through the application coordinator.</summary>
    /// <param name="id">Template identity.</param>
    /// <param name="service">Mutation coordinator.</param>
    /// <param name="cancellationToken">Request cancellation.</param>
    /// <returns>No content or not found.</returns>
    private static async Task<IResult> DeleteAsync([FromRoute] Guid id, [FromServices] ITemplateService service, CancellationToken cancellationToken)
    {
        return await service.DeleteAsync(id, cancellationToken).ConfigureAwait(false) ? Results.NoContent() : ApiErrors.Problem("not_found", 404);
    }
}
