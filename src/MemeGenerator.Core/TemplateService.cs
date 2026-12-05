namespace MemeGenerator.Core;

/// <summary>Coordinates validation, metadata and immutable image storage.</summary>
public interface ITemplateService
{
    /// <summary>Creates or updates a template without automatically retrying writes.</summary>
    /// <param name="id">Existing identity, or null for creation.</param>
    /// <param name="input">Untrusted definition.</param>
    /// <param name="image">Optional replacement image bytes.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Confirmed template or expected failure.</returns>
    Task<Outcome<TemplateModel>> SaveAsync(Guid? id, TemplateInputModel input, byte[]? image, CancellationToken cancellationToken);

    /// <summary>Deletes template metadata; objects are reclaimed later.</summary>
    /// <param name="id">Template identity.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Whether the template existed.</returns>
    Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>Reclaims a bounded batch of confirmed unreferenced objects.</summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Completion of this batch.</returns>
    Task CleanupAsync(CancellationToken cancellationToken);
}

/// <inheritdoc />
public sealed class TemplateService : ITemplateService
{
    private readonly ITemplateValidator _validator;
    private readonly IImageNormalizer _normalizer;
    private readonly ITemplateRepository _repository;
    private readonly IImageStore _images;

    /// <summary>Creates the mutation coordinator.</summary>
    /// <param name="validator">Definition validator.</param>
    /// <param name="normalizer">Image boundary validator.</param>
    /// <param name="repository">Metadata persistence.</param>
    /// <param name="images">Image persistence.</param>
    public TemplateService(ITemplateValidator validator, IImageNormalizer normalizer, ITemplateRepository repository, IImageStore images)
    {
        _validator = validator;
        _normalizer = normalizer;
        _repository = repository;
        _images = images;
    }

    /// <inheritdoc />
    public async Task<Outcome<TemplateModel>> SaveAsync(Guid? id, TemplateInputModel input, byte[]? image, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var error = _validator.Validate(input);
        if (error is not null) return new(null, error);
        var normalized = image is null ? null : _normalizer.Normalize(image);
        if (normalized?.Error is not null) return new(null, normalized.Error);
        if (id is null && normalized is null) return new(null, "image_required");
        cancellationToken.ThrowIfCancellationRequested();
        var lease = await _repository.LockAsync(cancellationToken).ConfigureAwait(false);
        await using (lease.ConfigureAwait(false))
        {
            var existing = id is null ? null : await _repository.GetAsync(id.Value, cancellationToken).ConfigureAwait(false);
            if (id is not null && existing is null) return new(null, "not_found");
            var key = existing?.ObjectKey ?? string.Empty;
            if (normalized?.Value is { } prepared)
            {
                key = $"{Guid.NewGuid():N}.png";
                cancellationToken.ThrowIfCancellationRequested();
                await _repository.ReserveAsync(key, cancellationToken).ConfigureAwait(false);
                await _images.PutAsync(key, prepared, cancellationToken).ConfigureAwait(false);
            }
            var model = new TemplateModel(id ?? Guid.NewGuid(), input.Name.Trim(), key,
                normalized?.Value?.Width ?? existing!.Width,
                normalized?.Value?.Height ?? existing!.Height, input.Zones);
            cancellationToken.ThrowIfCancellationRequested();
            var result = await _repository.SaveAsync(model, cancellationToken).ConfigureAwait(false);
            return new(result, null);
        }
    }

    /// <inheritdoc />
    public async Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var lease = await _repository.LockAsync(cancellationToken).ConfigureAwait(false);
        await using (lease.ConfigureAwait(false))
        {
            return await _repository.DeleteAsync(id, cancellationToken).ConfigureAwait(false);
        }
    }

    /// <inheritdoc />
    public async Task CleanupAsync(CancellationToken cancellationToken)
    {
        var lease = await _repository.LockAsync(cancellationToken).ConfigureAwait(false);
        await using (lease.ConfigureAwait(false))
        {
            var keys = await _repository.FindOrphansAsync(cancellationToken).ConfigureAwait(false);
            foreach (var key in keys)
            {
                await _images.DeleteAsync(key, cancellationToken).ConfigureAwait(false);
                await _repository.ForgetAsync(key, cancellationToken).ConfigureAwait(false);
            }
        }
    }
}
