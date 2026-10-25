using MemeGenerator.Core;
using MemeGenerator.Storage;

namespace MemeGenerator.Server;

/// <summary>Initializes storage and periodically reclaims confirmed orphan objects.</summary>
internal sealed class StorageWorker : BackgroundService
{
    private readonly ITemplateService _service;
    private readonly PostgresTemplateRepository _repository;
    private readonly S3ImageStore _images;
    private readonly ILogger<StorageWorker> _logger;

    /// <summary>Creates the storage lifecycle worker.</summary>
    /// <param name="service">Cleanup coordinator.</param>
    /// <param name="repository">Schema initializer.</param>
    /// <param name="images">Bucket initializer.</param>
    /// <param name="logger">Central background failure logger.</param>
    public StorageWorker(ITemplateService service, PostgresTemplateRepository repository, S3ImageStore images, ILogger<StorageWorker> logger)
    {
        _service = service; _repository = repository; _images = images; _logger = logger;
    }

    /// <inheritdoc />
    public override async Task StartAsync(CancellationToken cancellationToken)
    {
        await _repository.InitializeAsync(cancellationToken).ConfigureAwait(false);
        await _images.InitializeAsync(cancellationToken).ConfigureAwait(false);
        await base.StartAsync(cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(10));
        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken).ConfigureAwait(false))
            {
                try { await _service.CleanupAsync(stoppingToken).ConfigureAwait(false); }
                catch (Exception exception) when (exception is not OperationCanceledException)
                {
                    _logger.LogError(exception, "Operation {Operation} failed; reference {Reference}", "CleanupImages", Guid.NewGuid());
                }
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { }
    }
}
