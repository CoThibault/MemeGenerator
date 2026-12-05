using Amazon.Runtime;
using Amazon.S3;
using DotNet.Testcontainers.Builders;
using MemeGenerator.Core;
using MemeGenerator.Storage;
using Microsoft.Extensions.Logging.Abstractions;
using Npgsql;
using StbImageSharp;
using Testcontainers.PostgreSql;
using Xunit;

namespace MemeGenerator.IntegrationTests;

public sealed class TemplateChainTests
{
    [Fact]
    public async Task SaveAsync_PreservesImageAndZones_When_RealStoresCompleteLifecycle()
    {
        // Arrange
        await using var database = new PostgreSqlBuilder("postgres:18.6-alpine").Build();
        await using var seaweed = new ContainerBuilder("chrislusf/seaweedfs:4.50")
            .WithCommand("server", "-dir=/data", "-s3", "-ip=localhost", "-ip.bind=0.0.0.0", "-master.volumeSizeLimitMB=64")
            .WithPortBinding(8333, true).WithWaitStrategy(Wait.ForUnixContainer().UntilHttpRequestIsSucceeded(r => r.ForPort(8333).ForPath("/")))
            .Build();
        await database.StartAsync().ConfigureAwait(true);
        await seaweed.StartAsync().ConfigureAwait(true);
        await using var source = NpgsqlDataSource.Create(database.GetConnectionString());
        var repository = new PostgresTemplateRepository(source, NullLogger<PostgresTemplateRepository>.Instance);
        using var s3 = new AmazonS3Client(new BasicAWSCredentials("test", "test"), new AmazonS3Config
        { ServiceURL = $"http://{seaweed.Hostname}:{seaweed.GetMappedPublicPort(8333)}", ForcePathStyle = true, AuthenticationRegion = "us-east-1", MaxErrorRetry = 0 });
        var images = new S3ImageStore(s3, "templates", NullLogger<S3ImageStore>.Instance);
        await repository.InitializeAsync(CancellationToken.None).ConfigureAwait(true);
        await images.InitializeAsync(CancellationToken.None).ConfigureAwait(true);
        var sut = new TemplateService(new TemplateValidator(), new PngImageNormalizer(new()), repository, images);
        var encoded = await File.ReadAllBytesAsync(Path.Combine(AppContext.BaseDirectory, "coral.png")).ConfigureAwait(true);
        var input = new TemplateInputModel("Integration", new[] { new ZoneModel("Caption", 0.1, 0.1, 0.8, 0.3) });

        // Act: exercise the full chain with real intermediate components.
        var created = await sut.SaveAsync(null, input, encoded, CancellationToken.None).ConfigureAwait(true);
        var read = await repository.GetAsync(created.Value!.Id, CancellationToken.None).ConfigureAwait(true);
        using var stored = await s3.GetObjectAsync("templates", read!.ObjectKey).ConfigureAwait(true);
        using var bytes = new MemoryStream();
        await stored.ResponseStream.CopyToAsync(bytes).ConfigureAwait(true);
        var normalized = ImageResult.FromMemory(bytes.ToArray());
        var edited = await sut.SaveAsync(read.Id, input with { Name = "Edited" }, null, CancellationToken.None).ConfigureAwait(true);
        var listed = await repository.ListAsync("Edited", 1, CancellationToken.None).ConfigureAwait(true);
        var replacement = await sut.SaveAsync(read.Id, input with { Name = "Replaced" }, encoded, CancellationToken.None).ConfigureAwait(true);
        // Age the registry only in this disposable database, then exercise real orphan reclamation.
        await using var age = source.CreateCommand("UPDATE image_objects SET created_at=now()-interval '2 hours'");
        await age.ExecuteNonQueryAsync().ConfigureAwait(true);
        await sut.CleanupAsync(CancellationToken.None).ConfigureAwait(true);
        using var retained = await s3.GetObjectAsync("templates", replacement.Value!.ObjectKey).ConfigureAwait(true);
        var removedObject = await Record.ExceptionAsync(async () =>
        {
            using var old = await s3.GetObjectAsync("templates", read.ObjectKey).ConfigureAwait(true);
        }).ConfigureAwait(true);
        var deleted = await sut.DeleteAsync(read.Id, CancellationToken.None).ConfigureAwait(true);

        // Assert: the persisted lifecycle has preserved image dimensions and the ordered definition.
        Assert.True(created.Error is null && read.Zones.Length == 1 && normalized.Width == 500 && normalized.Height == 250
            && edited.Value!.ObjectKey == read.ObjectKey && listed.Total == 1 && deleted
            && replacement.Value.ObjectKey != read.ObjectKey && retained.HttpStatusCode == System.Net.HttpStatusCode.OK
            && removedObject is AmazonS3Exception { StatusCode: System.Net.HttpStatusCode.NotFound });
    }
}



