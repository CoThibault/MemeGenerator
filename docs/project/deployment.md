# Deployment and recovery

The local Compose environment is implemented. Production uses an existing Nginx TLS gateway; its hostname, network access policy, backup schedule and retention remain environment-specific decisions.

## Pinned components

.NET SDK 10.0.100 (user-selected installed SDK); ASP.NET and WASM runtime 10.0.13; PostgreSQL 18.6-alpine; SeaweedFS 4.50; Caddy 2.11.7-alpine; MudBlazor 9.11.0. NuGet versions and license metadata are listed in [third-party notices](../../THIRD-PARTY-NOTICES.md). Update runtime security patches before exposure and revalidate lock files and containers when updating.

## Networking and storage

The full stack publishes only Caddy. DEV and PROD publish only HTTP on 127.0.0.1:8080 by default; production TLS terminates at the platform Nginx. See [Nginx integration](nginx.md). In both environments, internal .NET, PostgreSQL and SeaweedFS traffic remains unchanged on the private Docker network. Gateway address configuration is documented in [HTTP gateway](../../README.md#http-gateway). PostgreSQL, S3 and filer interfaces use the internal `storage` network. Caddy also has an edge network. There is no host-debug override or published database/S3 port.

Caddy forwards only GET/HEAD `/images/{32-lowercase-hex}.png` without query parameters to the filer bucket. Other `/images` paths are rejected. Metadata/API/frontend requests go to .NET. The S3 bucket name is `templates`; change the server setting and Caddy route together if customizing it.

Named volumes retain PostgreSQL at `/var/lib/postgresql`, SeaweedFS data **and filer metadata** at `/data` (LevelDB2 configured in `infra/filer.toml`). Never remove volumes to fix an application startup problem. JSON container logs rotate at three 10 MiB files. Compose waits for the one-shot configuration initializer, storage health checks, and Caddy's internal probe of the server `/health` endpoint; the health endpoint indicates completed startup, not continuous dependency monitoring.

See [configuration and secrets](../../README.md#configuration-and-secrets) for actual generated files and runtime overrides. Production can inject equivalent runtime settings through environment variables or mounted secrets. Container images contain no local secrets; service-specific configuration volumes are populated at startup from `LOCAL/`. The full application runs under the Microsoft runtime image's unprivileged application user.

## Backup and recovery

For production, retain both `-f compose.yaml -f compose.production.yaml` arguments on every Compose command in this section; follow the [installation guide](../../deploy/README.md). For an installation using a dedicated environment file, retain its `--env-file` argument as well.

Back up PostgreSQL and SeaweedFS together while writes and the cleanup worker are stopped. An independent live copy of just one store is not a consistent application backup. For this first local version, use an offline volume backup:

1. Stop any host debugger/server. Stop the complete Compose stack without removing volumes: `docker compose stop`.
2. Archive the complete `memegenerator_postgres-data` and `memegenerator_seaweed-data` volumes using Docker Desktop volume export or a trusted volume-backup tool. Preserve Unix ownership/permissions. Also copy the matching `.env` and `LOCAL` configuration into protected backup storage. Never send secrets to source control.
3. Record the image tags, application commit, archive checksums and date with the backup. Start the stack again using the installation startup command (`--no-build` for production, `--build` for development).
4. To rehearse recovery, use a separate machine or an isolated Compose project and **new empty volumes**; keep the originals intact. Import both archives, restore their matching protected configuration, and use the same PostgreSQL major version and SeaweedFS version. For another Compose project, override the top-level project name (`docker compose -p memegenerator-restore ...`) and use a different Caddy port.
5. Start storage first, then the application. Verify template count, names and ordered zone geometry; fetch their images; create a temporary template, compose/copy a meme, replace its image and delete it. Only switch real traffic after that rehearsal succeeds.

A full archive/restore rehearsal has not been executed in this delivery. Persistence across application/container recreation was verified; the real integration test covers database/object lifecycle and orphan cleanup. Backup scheduling, off-machine encryption, retention and recovery objectives remain operational work for the deployment environment. Never use the initial schema migration as a restore mechanism.

## Initial migration and cross-store recovery

Before the first release, schema changes update the single initial migration `001_initial.sql`; no chain of development migrations is accumulated. Initial startup creates missing schema objects. It does **not** reconcile incompatible existing schemas or reset data; an incompatible pre-release schema needs an explicitly planned data-preserving migration or an explicitly authorized disposable reset.

[Implementation decisions](implementation.md#implementation-mechanisms) define mutation locking, immutable objects and delayed orphan cleanup. Writes are last-write-wins and not automatically retried. The one-hour cleanup grace period protects ambiguous commits; deletion does not immediately reclaim image bytes.

## Production adaptation

Use the existing platform Nginx as the HTTPS entry point, with the HTTP-only Caddy gateway provided by the shared Compose configuration and production overlay. See [release preparation](release.md) and [installation](../../deploy/README.md). See [Nginx integration](nginx.md) for startup, network restrictions and validation. The application deliberately has no user authentication or ownership. Docker Desktop is the validated local engine; Podman compatibility is intended but not tested. The single-node SeaweedFS trial topology and serialized mutations suit this initial version; capacity planning and high availability are outside this delivery.
