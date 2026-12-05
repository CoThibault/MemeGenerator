# Preparing a release

Release publication is manual and uses the organization's internal registry. No registry credentials, registry address, CI deployment or automatic Git tag are committed. Use a reviewed, clean checkout of the intended commit on the build machine. The target must support Linux containers; confirm its CPU architecture before building. Use Docker Compose 2.24.4 or later for the production overlay.

## Validate and publish

Run from the repository root with SDK 10.0.100 and a functioning Docker engine. Stop on any failed command. Check the runtime and dependency security updates before selecting the release commit (see [deployment](deployment.md)).

```bash
dotnet restore MemeGenerator.sln --locked-mode
dotnet build MemeGenerator.sln -c Release --no-restore
dotnet test tests/MemeGenerator.UnitTests -c Release --no-build
dotnet test tests/MemeGenerator.IntegrationTests -c Release --no-build
dotnet list MemeGenerator.sln package --vulnerable --include-transitive
```

The following example uses a Linux shell (or Git Bash), version `1.0.0`, and Linux AMD64. Replace the registry/repository and platform with the actual values. Use a fresh version rather than overwriting an existing release tag. Build only from the reviewed clean commit; the image labels bind the result to that commit and version.

```bash
VERSION=1.0.0
IMAGE=registry.example.com/memegenerator/server:$VERSION
REVISION=$(git rev-parse HEAD)
git status --short
# Stop if the working tree is not clean.
docker build --pull --platform linux/amd64 --label org.opencontainers.image.version="$VERSION" --label org.opencontainers.image.revision="$REVISION" -t "$IMAGE" .
```

Validate the exact local image in an isolated deployment directory (copy only the two Compose files, `infra/` and `.env.production.example`; copy the example to `.env` and set `MEME_IMAGE` to `$IMAGE`). Use a separate project name, port and directory so existing volumes and secrets remain untouched. Follow [Nginx integration](nginx.md#acceptance-checks) and [backup and recovery](deployment.md#backup-and-recovery). Start with `docker compose -f compose.yaml -f compose.production.yaml up -d --no-build --wait` (add `-p` before `up` to select your isolated project). Do not publish until the validation succeeds. Record results, including the target platform, in the release notes. Scan the resulting container images using the organization's approved scanner.

After human approval, authenticate using the organization's normal registry procedure, push the tested image (do not rebuild it), and record the digest reported by the registry. Create and push the annotated Git tag on the tested commit using the normal repository approval process.

```bash
docker login registry.example.com
docker push "$IMAGE"
git tag -a "v$VERSION" "$REVISION" -m "MemeGenerator $VERSION"
git push origin "v$VERSION"
```

## Produce the deployment archive

Create the archive from the exact tag, not the working tree. It contains no source code, generated secrets, local environment file, or persistent data.

```bash
mkdir -p artifacts
git archive --format=zip --output="artifacts/memegenerator-$VERSION.zip" "v$VERSION" compose.yaml compose.production.yaml .env.production.example infra deploy/README.md README.md AGENTS.md docs/project docs/agent-rules LICENSE THIRD-PARTY-NOTICES.md docs/licenses
```

Calculate the archive SHA-256 checksum (`sha256sum artifacts/memegenerator-$VERSION.zip` on Linux, or `Get-FileHash` in PowerShell). Provide the image reference (prefer the repository plus `@sha256:...` for an immutable deployment), archive, archive checksum, Git commit/tag, target architecture and release notes to the operator. Do not include registry credentials. If the target cannot pull public dependency images, mirror the pinned PostgreSQL, SeaweedFS and Caddy images in the internal registry and provide the corresponding references. The operator follows `deploy/README.md`. No source checkout, .NET SDK or build access is required on the target.
