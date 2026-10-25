# Deployment and recovery

The local Compose environment is implemented. Production hosting, TLS domain, external access policy, backup schedule and retention remain environment-specific decisions; no provider or pipeline is imposed.

## Pinned components

.NET SDK 10.0.100 (user-selected installed SDK); ASP.NET and WASM runtime 10.0.13; PostgreSQL 18.6-alpine; SeaweedFS 4.50; Caddy 2.11.7-alpine; Tailwind standalone 4.3.3. NuGet versions and license metadata are listed in [third-party notices](../../THIRD-PARTY-NOTICES.md). Update runtime security patches before exposure and revalidate lock files and containers when updating.

## Networking and storage

The full stack publishes only Caddy: HTTPS on 127.0.0.1:8443 and HTTP-to-HTTPS redirects on 127.0.0.1:8080. TLS terminates at Caddy; internal .NET, PostgreSQL and SeaweedFS traffic remains unchanged on the private Docker network. Certificate trust and address configuration are documented in [HTTPS](../../README.md#https). PostgreSQL, S3 and filer interfaces use the internal `storage` network. Caddy also has an edge network. There is no host-debug override or published database/S3 port.

Caddy forwards only GET/HEAD `/images/{32-lowercase-hex}.png` without query parameters to the filer bucket. Other `/images` paths are rejected. Metadata/API/frontend requests go to .NET. The S3 bucket name is `templates`; change the server setting and Caddy route together if customizing it.

Named volumes retain PostgreSQL at `/var/lib/postgresql`, SeaweedFS data **and filer metadata** at `/data` (LevelDB2 configured in `infra/filer.toml`), and Caddy data/configuration. Never remove volumes to fix an application startup problem. JSON container logs rotate at three 10 MiB files. Compose waits for the one-shot configuration initializer, storage health checks, and Caddy's internal probe of the server `/health` endpoint; the health endpoint indicates completed startup, not continuous dependency monitoring.

See [configuration and secrets](../../README.md#configuration-and-secrets) for actual generated files and runtime overrides. Production can inject equivalent runtime settings through environment variables or mounted secrets. Container images contain no local secrets; service-specific configuration volumes are populated at startup from `LOCAL/`. The full application runs under the Microsoft runtime image's unprivileged application user.

## Backup and recovery

Back up PostgreSQL and SeaweedFS together while writes and the cleanup worker are stopped. An independent live copy of just one store is not a consistent application backup. For this first local version, use an offline volume backup:

1. Stop any host debugger/server. Stop the complete Compose stack without removing volumes: `docker compose stop`.
2. Archive the complete `memegenerator_postgres-data` and `memegenerator_seaweed-data` volumes using Docker Desktop volume export or a trusted volume-backup tool. Preserve Unix ownership/permissions. Also copy the matching `.env` and `LOCAL` configuration into protected backup storage. Never send secrets to source control. Include Caddy data/config volumes if they contain production certificates.
3. Record the image tags, application commit, archive checksums and date with the backup. Start the stack again using `docker compose up -d --build --wait`.
4. To rehearse recovery, use a separate machine or an isolated Compose project and **new empty volumes**; keep the originals intact. Import both archives, restore their matching protected configuration, and use the same PostgreSQL major version and SeaweedFS version. For another Compose project, override the top-level project name (`docker compose -p memegenerator-restore ...`) and use a different Caddy port.
5. Start storage first, then the application. Verify template count, names and ordered zone geometry; fetch their images; create a temporary template, compose/copy a meme, replace its image and delete it. Only switch real traffic after that rehearsal succeeds.

A full archive/restore rehearsal has not been executed in this delivery. Persistence across application/container recreation was verified; the real integration test covers database/object lifecycle and orphan cleanup. Backup scheduling, off-machine encryption, retention and recovery objectives remain operational work for the deployment environment. Never use the initial schema migration as a restore mechanism.

## Initial migration and cross-store recovery

Before the first release, schema changes update the single initial migration `001_initial.sql`; no chain of development migrations is accumulated. Initial startup creates missing schema objects. It does **not** reconcile incompatible existing schemas or reset data; an incompatible pre-release schema needs an explicitly planned data-preserving migration or an explicitly authorized disposable reset.

[Implementation decisions](implementation.md#implementation-mechanisms) define mutation locking, immutable objects and delayed orphan cleanup. Writes are last-write-wins and not automatically retried. The one-hour cleanup grace period protects ambiguous commits; deletion does not immediately reclaim image bytes.

## Production adaptation

Use the same components with environment-specific bind address, DNS/TLS and trusted-network controls. The application deliberately has no user authentication or ownership. Configure the shared hostname and certificate trust as described in [HTTPS](../../README.md#https). Docker Desktop is the validated local engine; Podman compatibility is intended but not tested. The single-node SeaweedFS trial topology and serialized mutations suit this initial version; capacity planning and high availability are outside this delivery.
