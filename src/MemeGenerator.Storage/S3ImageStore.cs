using System.Diagnostics;
using Amazon.S3;
using Amazon.S3.Model;
using MemeGenerator.Core;
using Microsoft.Extensions.Logging;

namespace MemeGenerator.Storage;

/// <inheritdoc />
public sealed class S3ImageStore : IImageStore
{
    private readonly IAmazonS3 _client;
    private readonly ILogger<S3ImageStore> _logger;
    private readonly string _bucket;

    /// <summary>Creates an S3 image store for an application-owned bucket.</summary>
    /// <param name="client">Authenticated internal client.</param>
    /// <param name="bucket">Bucket name.</param>
    /// <param name="logger">Timing logger.</param>
    public S3ImageStore(IAmazonS3 client, string bucket, ILogger<S3ImageStore> logger)
    {
        _client = client;
        _bucket = bucket;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task PutAsync(string key, ImageModel image, CancellationToken cancellationToken)
    {
        var started = Stopwatch.GetTimestamp();
        using var stream = new MemoryStream(image.Bytes, false);
        await _client.PutObjectAsync(new PutObjectRequest
        {
            BucketName = _bucket, Key = key, InputStream = stream, ContentType = "image/png",
            UseChunkEncoding = false
        }, cancellationToken).ConfigureAwait(false);
        _logger.LogInformation("Storage {Operation} completed in {ElapsedMs} ms", "UploadImage", Stopwatch.GetElapsedTime(started).TotalMilliseconds);
    }

    /// <inheritdoc />
    public async Task DeleteAsync(string key, CancellationToken cancellationToken)
    {
        var started = Stopwatch.GetTimestamp();
        await _client.DeleteObjectAsync(_bucket, key, cancellationToken).ConfigureAwait(false);
        _logger.LogInformation("Storage {Operation} completed in {ElapsedMs} ms", "DeleteImage", Stopwatch.GetElapsedTime(started).TotalMilliseconds);
    }

    /// <summary>Creates the dedicated bucket if missing without changing existing data.</summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Initialization completion.</returns>
    public async Task InitializeAsync(CancellationToken cancellationToken)
    {
        try { await _client.GetBucketLocationAsync(_bucket, cancellationToken).ConfigureAwait(false); }
        catch (AmazonS3Exception exception) when (exception.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            await _client.PutBucketAsync(_bucket, cancellationToken).ConfigureAwait(false);
        }
    }
}
