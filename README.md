# MemeGenerator

A usable .NET 10 / Blazor WebAssembly meme studio: create reusable templates, draw text zones, browse the shared catalogue, and render/copy/download PNG memes in the browser. English and French resources use `.resx`; light and dark themes adapt to small screens.

## Start locally

Prerequisites: Docker with Compose v2 and Linux containers (Docker Desktop on Windows). Building or testing .NET outside Docker additionally uses SDK **10.0.100**, pinned by `global.json`. No PowerShell script or Node/npm installation is required to start the application.

From the repository directory:

```powershell
docker compose up -d --build --wait
```

Open **http://localhost:8080**. Compose generates missing secrets under ignored `LOCAL/`, builds the Release application and starts PostgreSQL, SeaweedFS and Caddy with persistent volumes. Subsequent runs preserve secrets and data. The first build needs internet access to the official container registries and NuGet.

```powershell
# Stop without deleting persistent data:
docker compose down
# Start again:
docker compose up -d --build --wait
# Diagnostics:
docker compose logs --tail 100 server
```

Do not use `down -v` on data you want to keep. See [backup and recovery](docs/project/deployment.md#backup-and-recovery).

## HTTP gateway

Caddy serves the frontend, API and images over HTTP in every environment. It does not manage HTTPS, redirects or certificates. Customize `MEME_PORT` (HTTP port) and `MEME_BIND` in an ignored `.env` file at the repository root. Shell environment variables take precedence. For an existing installation, copy `LOCAL/compose.env` to `.env` once to preserve customized addresses; alternatively pass `--env-file LOCAL/compose.env` to every Compose command.

For **PROD behind the platform Nginx**, use the production Compose overlay and a published image. See [release preparation](docs/project/release.md), [installation](deploy/README.md) and [Nginx integration](docs/project/nginx.md). Nginx owns HTTPS and certificates.

## Try the complete workflow

1. Choose **New template**, enter a name and choose a JPEG, PNG or static WebP image (at most 10 MiB / 20 megapixels).
2. Name each zone. Drag it on the preview and resize with its lower-right handle, or use the numeric controls. Add/remove zones as needed, then save.
3. Enter optional captions. The live preview wraps and shrinks text within each zone. Copy the PNG or download it; the longest edge is at most 500 pixels, without enlarging small images.
4. Return to the catalogue, search by name, select a template to compose another meme, or edit its name/zones. Replacing its image resets its zones. Deletion requires confirmation.
5. Switch language (FR/EN) and theme in the header. Preferences are stored only in this browser. Generated captions and memes are never saved on the server.

Impact is used when installed on the device. A visible warning indicates the system-font fallback. No font or user-supplied reference image is redistributed. Clipboard image support requires a compatible browser and a secure context (localhost works); download remains available.

## Solution and Rider

Open `MemeGenerator.sln` to edit, build, and test the code. Select the shared **MemeGenerator - Compose** run configuration and use **Run** to build and start `compose.yaml` through Rider's native Docker Compose integration. It uses the Docker connection named **Docker** and preserves named volumes when bringing the stack down. This configuration does not refer to a .NET launch profile or a PowerShell script. See [Rider's Docker Compose documentation](https://www.jetbrains.com/help/rider/Docker-compose_run_configuration.html).

Application startup remains defined in `compose.yaml`; the equivalent terminal command is `docker compose up -d --build --wait`. There is no host-debug Compose override. Debug/Release solution build configurations remain available for compiling the code.

## Configuration and secrets

The one-shot `initialize` Compose service creates files under ignored `LOCAL/` only when absent, before PostgreSQL and SeaweedFS start. It reuses the pinned PostgreSQL image without network access. Existing settings and credentials are preserved. Protect this folder like a password store; it is deliberately local plaintext. Do not commit or share it.

| File / setting | Purpose / default |
| --- | --- |
| `LOCAL/database-password.txt` | Random PostgreSQL password, copied to its private runtime configuration volume. |
| `LOCAL/s3-access-key.txt`, `s3-secret-key.txt` | Random storage credentials used to create the two configuration files below. |
| `LOCAL/s3.json` | SeaweedFS S3 identity configuration; copied to its private runtime configuration volume. |
| `LOCAL/settings.json` | `ConnectionStrings:Database` and `Storage:Endpoint`, `AccessKey`, `SecretKey`, `Bucket`. Loaded only by the server. |
| `.env` (optional, repository root) | `MEME_BIND=127.0.0.1`, `MEME_PORT=8080` (HTTP gateway). Existing files use these defaults for missing keys. |
| `MEME_SETTINGS_FILE` | Override the server JSON settings file path. |
| `Database__Host` | Container-only host override; switches PostgreSQL to port 5432. |
| `Storage__Endpoint` | Overrides the endpoint; full stack uses `http://seaweed:8333`. |
| `Images:MaxBytes`, `MaxPixels`, `MaxEdge` | Server upper bounds (10 MiB, 20 million, 500). The browser has the fixed V1 limits described above; lowering server limits may reject browser uploads. |

Environment variables override JSON; use double underscores for nested keys. Keep the `templates` bucket aligned with `infra/Caddyfile` if customizing it. Updating source credential files does not regenerate existing settings or rotate an initialized database password. Coordinate rotation across the database, S3 identity and server settings.

The source/image build context excludes `LOCAL/`. The initializer copies each service's configuration into a separate named volume, mounted read-only by that service. These runtime volumes contain secrets and must be protected like `LOCAL/`; they can be reconstructed from that folder. Secrets are never bundled into WASM or the server image. JSON logs rotate at 3 files of 10 MiB per container. Unexpected API failures return a reference for server logs without exposing exception details.

## Build and verification

```powershell
dotnet restore MemeGenerator.sln --locked-mode
dotnet build MemeGenerator.sln --no-restore
dotnet test tests/MemeGenerator.UnitTests --no-restore
dotnet test tests/MemeGenerator.IntegrationTests --no-restore
dotnet list MemeGenerator.sln package --vulnerable --include-transitive
```

Integration tests require Docker and start disposable real PostgreSQL/SeaweedFS instances. MudBlazor assets are supplied by NuGet; no separate CSS compilation or Node/npm installation is required.

See [verification results and remaining limits](docs/project/verification.md), [implementation decisions](docs/project/implementation.md), [architecture](docs/project/architecture.md), and [deployment](docs/project/deployment.md). Tests use xUnit and NSubstitute. Contracts, internal models, persistence objects and presentation adapters have separate responsibilities.

## Access and production limits

There is no authentication or ownership: anyone who can reach the application can manage every template. The default entry point binds only to localhost. A shared deployment needs environment-specific network access controls and a trusted TLS certificate; see [Nginx integration](docs/project/nginx.md). No hosting provider, VPS or pipeline is imposed. Simultaneous edits use last-write-wins; writes are serialized for cross-store consistency. No duplicate-image detection, collaborative editing or saved meme history is provided.

## License

Project code uses the [MIT license](LICENSE). [Third-party notices](THIRD-PARTY-NOTICES.md) inventory pinned dependencies and retained licenses. Npgsql's PostgreSQL license is an explicit approved exception; StbImageSharp is used under its MIT option. Impact is not bundled. SkiaSharp is not part of the final dependencies.

For CI/CD, inject equivalent runtime settings from protected GitLab (or other CI) secret storage. Do not pass runtime secrets as Docker build arguments or commit generated local files. Release publication is manual; see [release preparation](docs/project/release.md).
