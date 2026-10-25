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

For an installation using the production certificate overlay below, retain its `--env-file` and both `-f` arguments on every Compose command in this section. Also back up the external certificate directory if it is outside `LOCAL/`.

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

## Production with an external certificate

`compose.yaml` retains automatic HTTPS for DEV, including the existing localhost certificate authority. `compose.prod.yaml` explicitly selects the external-certificate snippet in the shared `infra/Caddyfile` and disables automatic certificate issuance; the explicit HTTPS listener and HTTP redirect remain enabled. Routing rules remain identical. No application code or image rebuild is needed to change certificates. The overlay does not provide authentication, offline image delivery, backups or other production operations.

Use a separate deployment directory/machine for PROD. DEV and PROD in the same directory otherwise share the default Compose project, `LOCAL/` secrets and volumes; changing the overlay is not environment isolation. Execute the following commands from the production repository root. Docker with Compose v2 and Linux containers is required.

### Certificate files and trust

Create `LOCAL/certificates/` and supply these files before starting Caddy:

- `fullchain.pem`: PEM server certificate followed by its intermediate certificates, in chain order. Its subject alternative names must cover the exact `MEME_HOST` used by clients.
- `privkey.pem`: matching, unencrypted PEM private key. Restrict host permissions to the deployment administrators and the container runtime; Caddy must be able to read it. Never distribute the private key to clients.

A `.pfx`/`.p12` bundle must first be exported to these PEM files using your organization's certificate tooling. A public certificate without its matching private key is insufficient. `LOCAL/` is already excluded from Git and the Docker build context. Alternatively, set `MEME_CERTIFICATES_DIR` to an existing absolute host directory outside the repository (use forward slashes for Windows paths); keep the same filenames. The certificate directory is mounted read-only only into Caddy. Missing directories are not automatically created, and missing, malformed or mismatched files cause Caddy validation/startup to fail instead of falling back to an automatically issued certificate.

Configure internal DNS to resolve `MEME_HOST` to the server. Client devices must trust the issuing authority; distribute your organization's public root certificate when necessary, not the DEV Caddy root. Allow access to the configured Caddy ports only from the intended network. External PEM loading does not require public certificate issuance or Internet access. See [Caddy's TLS directive](https://caddyserver.com/docs/caddyfile/directives/tls).

### Environment and startup

Create an ignored `LOCAL/production.env` with values appropriate to your network:

```dotenv
MEME_HOST=memes.intranet.example
MEME_BIND=0.0.0.0
MEME_PORT=80
MEME_HTTPS_PORT=443
MEME_CERTIFICATES_DIR=./LOCAL/certificates
```

Replace the example hostname with the name covered by the certificate. `MEME_BIND` can be the server's specific LAN address instead of all interfaces. Shell environment variables override this file. The overlay requires a nonempty `MEME_HOST`; the remaining address/port defaults still come from the base Compose file, so use the explicit values above for a shared deployment. `MEME_TLS_MODE` and `MEME_AUTO_HTTPS` are set internally by the overlay and need not be configured by the operator.

Validate the merged configuration and certificate/key loading before starting or replacing the service:

```powershell
docker compose --env-file LOCAL/production.env -f compose.yaml -f compose.prod.yaml config --quiet
docker compose --env-file LOCAL/production.env -f compose.yaml -f compose.prod.yaml run --rm --no-deps caddy caddy validate --config /etc/caddy/Caddyfile --adapter caddyfile
```

Proceed only if both commands succeed. Validation checks configuration and key loading, not client trust, DNS resolution or certificate suitability for the requested hostname. The temporary validation container publishes no service ports.

For an initial installation where build dependencies and images are available:

```powershell
docker compose --env-file LOCAL/production.env -f compose.yaml -f compose.prod.yaml up -d --build --wait
```

The first build still needs registries and NuGet. In a disconnected environment, prepare and transfer all required images beforehand; this certificate overlay alone does not create an offline installation package.

For an already running installation, apply the overlay to Caddy without rebuilding or restarting storage:

```powershell
docker compose --env-file LOCAL/production.env -f compose.yaml -f compose.prod.yaml up -d --no-deps --force-recreate caddy
docker compose --env-file LOCAL/production.env -f compose.yaml -f compose.prod.yaml logs --tail 100 caddy
```

From another network workstation, open the configured HTTPS hostname without bypassing certificate warnings. Check the certificate name, issuer, expiry and chain, then exercise catalogue/image loading and PNG clipboard copying. Also check HTTP redirects to that hostname and HTTPS port. The existing `/health` probe does not verify any of these TLS/client properties.

Always retain `--env-file LOCAL/production.env -f compose.yaml -f compose.prod.yaml` for subsequent production start, stop, diagnostics and recovery commands. Running only the base configuration restores automatic certificate behavior and removes the external certificate mount when Caddy is recreated.

### Renewal

Caddy does not automatically renew certificates loaded from these files. Arrange renewal with the issuer before expiry. Preserve the previous working pair in protected storage, replace both files in the mounted directory, and rerun the validation commands above. Only after successful validation, restart Caddy to load the replacement pair:

```powershell
docker compose --env-file LOCAL/production.env -f compose.yaml -f compose.prod.yaml restart caddy
```

This briefly interrupts HTTPS. The Caddy admin API is disabled, so API-based reload is unavailable. Verify the newly served certificate from a client. If validation fails, restore the previous pair before any restart; if the replacement fails after restart, restore the still-valid previous pair and restart again. A changed mount directory or environment requires the `up --no-deps --force-recreate caddy` command instead of `restart`.
