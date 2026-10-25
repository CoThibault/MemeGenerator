namespace MemeGenerator.Core;

/// <summary>Persists template metadata and the image lifecycle registry.</summary>
public interface ITemplateRepository
{
    /// <summary>Serializes mutations and cleanup across application instances.</summary>
    /// <param name="cancellationToken">Cancellation for lock acquisition.</param>
    /// <returns>A lease that releases the lock on disposal.</returns>
    Task<IAsyncDisposable> LockAsync(CancellationToken cancellationToken);

    /// <summary>Loads a template.</summary>
    /// <param name="id">Template identity.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The template or null.</returns>
    Task<TemplateModel?> GetAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>Searches a bounded catalogue page.</summary>
    /// <param name="search">Name substring.</param>
    /// <param name="page">One-based page.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The page and total count.</returns>
    Task<TemplatePageModel> ListAsync(string search, int page, CancellationToken cancellationToken);

    /// <summary>Durably records an object key before any upload.</summary>
    /// <param name="key">Immutable object key.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Completion of the reservation.</returns>
    Task ReserveAsync(string key, CancellationToken cancellationToken);

    /// <summary>Atomically saves metadata and zones while the mutation lease is held.</summary>
    /// <param name="model">Valid template.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The confirmed template.</returns>
    Task<TemplateModel> SaveAsync(TemplateModel model, CancellationToken cancellationToken);

    /// <summary>Removes a template while retaining its object registry entry.</summary>
    /// <param name="id">Template identity.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Whether a template was removed.</returns>
    Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>Finds old registered objects without template references under the mutation lock.</summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>At most 100 reclaimable keys.</returns>
    Task<string[]> FindOrphansAsync(CancellationToken cancellationToken);

    /// <summary>Forgets a confirmed deleted object.</summary>
    /// <param name="key">Object identity.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Completion of the removal.</returns>
    Task ForgetAsync(string key, CancellationToken cancellationToken);
}

/// <summary>Stores normalized image bytes in object storage.</summary>
public interface IImageStore
{
    /// <summary>Uploads a new immutable PNG object.</summary>
    /// <param name="key">Reserved object key.</param>
    /// <param name="image">Validated image.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Completion of the upload.</returns>
    Task PutAsync(string key, ImageModel image, CancellationToken cancellationToken);

    /// <summary>Deletes an unreferenced object, including an already absent object.</summary>
    /// <param name="key">Unreferenced key.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Completion of deletion.</returns>
    Task DeleteAsync(string key, CancellationToken cancellationToken);
}

/// <summary>Validates and normalizes untrusted encoded images.</summary>
public interface IImageNormalizer
{
    /// <summary>Decodes a supported static image within configured limits.</summary>
    /// <param name="bytes">Untrusted encoded bytes.</param>
    /// <returns>Normalized PNG or a functional error.</returns>
    Outcome<ImageModel> Normalize(byte[] bytes);
}
