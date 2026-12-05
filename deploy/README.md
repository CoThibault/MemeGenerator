# Installing a published MemeGenerator release

Extract the release archive into a dedicated, persistent deployment directory on the target. Prerequisites: Docker with Linux containers, Compose 2.24.4 or later, access to the application registry and the three dependency images, and the platform Nginx HTTPS gateway. No SDK or source build is required.

Copy `.env.production.example` to `.env` and edit it:

- `MEME_IMAGE`: exact published application tag, or preferably repository plus immutable digest supplied with the release.
- `MEME_BIND` and `MEME_PORT`: see the [Nginx integration guide](../docs/project/nginx.md). Default `127.0.0.1:8080` suits Nginx on the same host outside Docker.
- Optional dependency references: use the matching pinned versions from an internal mirror if public registries are unavailable. PostgreSQL serves both initialization and database roles.

Authenticate to private registries using the organization's standard Docker login procedure. Restrict the deployment directory (including generated `LOCAL/`) and Docker access to authorized operators. The application has no user authentication; enforce access restrictions at Nginx and restrict direct HTTP access to the gateway.

Run all commands from the deployment directory, using both Compose files. Retain the project name and directory for every operation. Shell environment variables override `.env` values.

```bash
docker compose -f compose.yaml -f compose.production.yaml config --quiet
docker compose -f compose.yaml -f compose.production.yaml pull
docker compose -f compose.yaml -f compose.production.yaml run --rm --no-deps caddy caddy validate --config /etc/caddy/Caddyfile --adapter caddyfile
docker compose -f compose.yaml -f compose.production.yaml up -d --no-build --wait
docker compose -f compose.yaml -f compose.production.yaml ps
```

Configure platform DNS and Nginx and complete the [acceptance checks](../docs/project/nginx.md#acceptance-checks). The public hostname is configured at Nginx, not in the application. HTTPS is required for browser clipboard image copying outside localhost.

## Operation and updates

Use the same Compose files for `logs`, `stop`, `start`, `ps` or `down`. Never use `down -v` for an installation whose data you want to retain. Running services have a restart policy; after host reboot verify readiness and run the same `up -d --no-build --wait` command if necessary.

Before an update, review release notes and storage compatibility, and take a consistent backup using [backup and recovery](../docs/project/deployment.md#backup-and-recovery). Keep the previous archive, image digest and protected configuration. Replace the tracked deployment files with those of the new release in the same directory, retaining `.env`, `LOCAL/` and volumes; update `MEME_IMAGE` and any explicitly required configuration. Repeat the installation commands and acceptance checks. Rollback requires compatible stored data or restoration of the matching coordinated backup; restoring only one data store is not sufficient.
