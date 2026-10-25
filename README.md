# MemeGenerator

A usable .NET 10 / Blazor WebAssembly meme studio: create reusable templates, draw text zones, browse the shared catalogue, and render/copy/download PNG memes in the browser. English and French resources use `.resx`; light and dark themes adapt to small screens.

## Start locally

Prerequisites: Docker Desktop with Linux containers, Windows PowerShell 5.1 or PowerShell 7, and Windows curl.exe. Host development additionally uses the installed **.NET SDK 10.0.100**, pinned by `global.json`. No Node/npm installation is required.

From the repository directory:

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Start-Local.ps1
```

Open **https://localhost:8443**. The first run generates ignored local secrets, builds the Release application and starts PostgreSQL, SeaweedFS and Caddy with persistent volumes. Subsequent runs preserve secrets and data. The first build needs internet access to the official container registries and NuGet.

```powershell
# Stop without deleting persistent data:
docker compose --env-file LOCAL/compose.env --profile full down
# Start again:
powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Start-Local.ps1
# Diagnostics:
docker compose --env-file LOCAL/compose.env --profile full logs --tail 100 server
```

Do not use `down -v` on data you want to keep. See [backup and recovery](docs/project/deployment.md#backup-and-recovery).

## HTTPS

Caddy serves the frontend, API and images over the same HTTPS origin. HTTP on port 8080 only redirects to the configured HTTPS origin, preserving the path, query and request method. Open HTTPS directly when sending data. Internal container traffic remains on the private Docker network without additional TLS.

For localhost, Caddy creates and renews a local certificate. Its authority persists in the `caddy-data` volume. The startup script exports only its public root certificate to `LOCAL/caddy-root.crt` and checks HTTPS with that certificate, without disabling certificate validation. For the local CA only, curl tolerates unavailable revocation information because Caddy does not publish a revocation endpoint; certificate-chain and hostname checks remain enabled. It does not change Windows trust automatically. After the first startup, trust this installation's root for your Windows user:

```powershell
Import-Certificate -FilePath LOCAL/caddy-root.crt -CertStoreLocation Cert:\CurrentUser\Root
```

Restart the browser if necessary, then open **https://localhost:8443**. Browsers with a separate certificate store also need this root imported. Do not bypass browser certificate errors or distribute Caddy's private CA keys. Recreating the Caddy data volume creates a different authority and requires replacing the trusted root.

Customize `MEME_HOST` (hostname only), `MEME_HTTPS_PORT`, `MEME_PORT` (HTTP port) and `MEME_BIND` in `LOCAL/compose.env`. Existing files need no migration: missing keys default to localhost and 8443. Shell environment variables take precedence. The IDE browser URL uses the default address; open a customized address manually.

For a public deployment, set the real DNS hostname, `MEME_BIND=0.0.0.0`, `MEME_PORT=80` and `MEME_HTTPS_PORT=443`. Point DNS to the host and allow inbound ports 80/443; Caddy obtains and renews publicly trusted certificates automatically. For private network names, provision a certificate trusted by all client devices or distribute the local Caddy root through your organization's trust process. The automatic root export in the startup script is limited to localhost; other names use the host's normal certificate trust for readiness checks. See [Caddy automatic HTTPS](https://caddyserver.com/docs/automatic-https) for certificate requirements.

## Try the complete workflow

1. Choose **New template**, enter a name and choose a JPEG, PNG or static WebP image (at most 10 MiB / 20 megapixels).
2. Name each zone. Drag it on the preview and resize with its lower-right handle, or use the numeric controls. Add/remove zones as needed, then save.
3. Enter optional captions. The live preview wraps and shrinks text within each zone. Copy the PNG or download it; the longest edge is at most 500 pixels, without enlarging small images.
4. Return to the catalogue, search by name, select a template to compose another meme, or edit its name/zones. Replacing its image resets its zones. Deletion requires confirmation.
5. Switch language (FR/EN) and theme in the header. Preferences are stored only in this browser. Generated captions and memes are never saved on the server.

Impact is used when installed on the device. A visible warning indicates the system-font fallback. No font or user-supplied reference image is redistributed. Clipboard image support requires a compatible browser and a secure context (localhost works); download remains available.

## Solution and Rider

Open `MemeGenerator.sln`. Shared run configurations target Rider 2026.2.1:

- **MemeGenerator - Containers** runs the complete container stack.
- **MemeGenerator - Prepare storage** starts container dependencies for a host server.
- **MemeGenerator - Debug** runs dependency preparation before building and debugging the server; open https://localhost:8443 through Caddy.

Rider itself was not used for final validation, following the user's withdrawal of that permission. The underlying PowerShell launch scripts and the host/server and container paths were exercised independently. Configuration discovery and debugger attachment remain a manual IDE check.

Equivalent host debugging without an IDE:

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Start-Local.ps1 -DebugDependencies
dotnet run --project src/MemeGenerator.Server --launch-profile MemeGenerator
```

Stop the host process before returning to the full container configuration. The debug override exposes PostgreSQL on loopback port 54329 and S3 on loopback port 8339; the complete stack does not publish these ports.

## Configuration and secrets

`scripts/Initialize-Local.ps1` creates files under ignored `LOCAL/` only when absent. Protect this folder like a password store; it is deliberately local plaintext. Do not commit or share it.

| File / setting | Purpose / default |
| --- | --- |
| `LOCAL/database-password.txt` | Random PostgreSQL password, supplied as a Compose secret. |
| `LOCAL/s3-access-key.txt`, `s3-secret-key.txt` | Random storage credentials used to create the two configuration files below. |
| `LOCAL/s3.json` | SeaweedFS S3 identity configuration; runtime secret mount. |
| `LOCAL/settings.json` | `ConnectionStrings:Database` and `Storage:Endpoint`, `AccessKey`, `SecretKey`, `Bucket`. Loaded only by the server. |
| `LOCAL/compose.env` | `MEME_BIND=127.0.0.1`, `MEME_PORT=8080` (HTTP redirect), `MEME_HOST=localhost`, `MEME_HTTPS_PORT=8443`. Existing files use these defaults for missing keys. |
| `MEME_SETTINGS_FILE` | Override the server JSON settings file path. |
| `Database__Host` | Container-only host override; switches PostgreSQL to port 5432. |
| `Storage__Endpoint` | Overrides the endpoint; full stack uses `http://seaweed:8333`. |
| `Images:MaxBytes`, `MaxPixels`, `MaxEdge` | Server upper bounds (10 MiB, 20 million, 500). The browser has the fixed V1 limits described above; lowering server limits may reject browser uploads. |

Environment variables override JSON; use double underscores for nested keys. Keep the `templates` bucket aligned with `infra/Caddyfile` if customizing it. Updating source credential files does not regenerate existing settings or rotate an initialized database password. Coordinate rotation across the database, S3 identity and server settings.

The source/image build context excludes `LOCAL/`. Secrets are mounted at runtime, never bundled into WASM or the server image. JSON logs rotate at 3 files of 10 MiB per container. Unexpected API failures return a reference for server logs without exposing exception details.

## Build and verification

```powershell
dotnet restore MemeGenerator.sln --locked-mode
dotnet build MemeGenerator.sln --no-restore
dotnet test tests/MemeGenerator.UnitTests --no-restore
dotnet test tests/MemeGenerator.IntegrationTests --no-restore
dotnet list MemeGenerator.sln package --vulnerable --include-transitive
# Only after changing Tailwind inputs:
powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Build-Styles.ps1
```

Integration tests require Docker and start disposable real PostgreSQL/SeaweedFS instances. The Tailwind script downloads the pinned official standalone CLI into ignored `LOCAL/tools`; generated CSS is checked in so normal .NET builds do not need the CLI.

See [verification results and remaining limits](docs/project/verification.md), [implementation decisions](docs/project/implementation.md), [architecture](docs/project/architecture.md), and [deployment](docs/project/deployment.md). Tests use xUnit and NSubstitute. Contracts, internal models, persistence objects and presentation adapters have separate responsibilities.

## Access and production limits

There is no authentication or ownership: anyone who can reach the application can manage every template. The default entry point binds only to localhost. A shared deployment needs environment-specific network access controls and a trusted TLS certificate; see [HTTPS](#https). No hosting provider, VPS or pipeline is imposed. Simultaneous edits use last-write-wins; writes are serialized for cross-store consistency. No duplicate-image detection, collaborative editing or saved meme history is provided.

## License

Project code uses the [MIT license](LICENSE). [Third-party notices](THIRD-PARTY-NOTICES.md) inventory pinned dependencies and retained licenses. Npgsql's PostgreSQL license is an explicit approved exception; StbImageSharp is used under its MIT option. Impact is not bundled. SkiaSharp is not part of the final dependencies.

For CI/CD, inject equivalent runtime settings from protected GitLab (or other CI) secret storage. Do not pass runtime secrets as Docker build arguments or commit generated local files. No pipeline is supplied.
