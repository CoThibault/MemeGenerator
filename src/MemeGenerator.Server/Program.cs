using Amazon.Runtime;
using Amazon.S3;
using MemeGenerator.Core;
using MemeGenerator.Server;
using MemeGenerator.Storage;
using Microsoft.AspNetCore.Http.Features;
using Npgsql;

var builder = WebApplication.CreateBuilder(args);
builder.WebHost.UseStaticWebAssets();
var settingsPath = Environment.GetEnvironmentVariable("MEME_SETTINGS_FILE") ?? Path.GetFullPath("../../LOCAL/settings.json", builder.Environment.ContentRootPath);
builder.Configuration.AddJsonFile(settingsPath, optional: true, reloadOnChange: false).AddEnvironmentVariables();
builder.Logging.ClearProviders();
builder.Logging.AddJsonConsole();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ApiExceptionHandler>();
builder.Services.AddOpenApi();
var limits = builder.Configuration.GetSection("Images").Get<ImageLimits>() ?? new ImageLimits();
if (limits.MaxBytes is < 1 or > 100_000_000 || limits.MaxPixels is < 1 or > 100_000_000 || limits.MaxEdge is < 1 or > 500)
    throw new InvalidOperationException("Invalid image limits.");
builder.Services.AddSingleton(limits);
builder.WebHost.ConfigureKestrel(options => options.Limits.MaxRequestBodySize = limits.MaxBytes + 65536);
builder.Services.Configure<FormOptions>(options => { options.MultipartBodyLengthLimit = limits.MaxBytes + 65536; options.ValueLengthLimit = 16000; });
var database = new NpgsqlConnectionStringBuilder(builder.Configuration.GetConnectionString("Database") ?? throw new InvalidOperationException("Database configuration is required."));
if (builder.Configuration["Database:Host"] is { } databaseHost) { database.Host = databaseHost; database.Port = 5432; }
builder.Services.AddSingleton(NpgsqlDataSource.Create(database.ConnectionString));
builder.Services.AddSingleton<IAmazonS3>(_ => new AmazonS3Client(
    new BasicAWSCredentials(builder.Configuration["Storage:AccessKey"], builder.Configuration["Storage:SecretKey"]),
    new AmazonS3Config { ServiceURL = builder.Configuration["Storage:Endpoint"], ForcePathStyle = true, AuthenticationRegion = "us-east-1", MaxErrorRetry = 0, Timeout = TimeSpan.FromSeconds(30) }));
builder.Services.AddSingleton<PostgresTemplateRepository>();
builder.Services.AddSingleton<ITemplateRepository>(sp => sp.GetRequiredService<PostgresTemplateRepository>());
builder.Services.AddSingleton(sp => new S3ImageStore(sp.GetRequiredService<IAmazonS3>(), builder.Configuration["Storage:Bucket"] ?? "templates", sp.GetRequiredService<ILogger<S3ImageStore>>()));
builder.Services.AddSingleton<IImageStore>(sp => sp.GetRequiredService<S3ImageStore>());
builder.Services.AddSingleton<ITemplateValidator, TemplateValidator>();
builder.Services.AddSingleton<IImageNormalizer, PngImageNormalizer>();
builder.Services.AddSingleton<ITemplateService, TemplateService>();
builder.Services.AddHostedService<StorageWorker>();
var app = builder.Build();
app.UseExceptionHandler(new ExceptionHandlerOptions { SuppressDiagnosticsCallback = _ => true });
app.Use(async (context, next) =>
{
    context.Response.Headers.XContentTypeOptions = "nosniff";
    if (context.Request.Method is "POST" or "PUT" or "DELETE")
    {
        var origin = context.Request.Headers.Origin.ToString();
        if (context.Request.Headers["Sec-Fetch-Site"] == "cross-site" ||
            (origin.Length > 0 && (!Uri.TryCreate(origin, UriKind.Absolute, out var uri) || uri.Authority != context.Request.Host.Value)))
        {
            await ApiErrors.Problem("invalid_origin", 403).ExecuteAsync(context).ConfigureAwait(false);
            return;
        }
    }
    await next(context).ConfigureAwait(false);
});
app.MapTemplates();
app.MapGet("/health", () => Results.Ok(new { status = "ready" }));
app.MapOpenApi();
app.UseBlazorFrameworkFiles();
app.UseStaticFiles();
app.MapFallbackToFile("index.html");
await app.RunAsync().ConfigureAwait(false);
