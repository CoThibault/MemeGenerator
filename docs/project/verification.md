# Verification record

Executed on 25 October 2026 on Windows with Docker Desktop Linux containers, on `codex/memegenerator-v1`. No push, merge or publication was performed.

## Completed checks

| Check | Observed result |
| --- | --- |
| .NET solution build with SDK 10.0.100 | Succeeded, zero warnings and errors. |
| xUnit unit tests | 32 passed: core validation/orchestration, bounded PNG validation, frontend failure/confirmation/state behavior. |
| Real integration test | 1 passed with disposable PostgreSQL 18.6 and SeaweedFS 4.50: create/read metadata, zones and image, rename/search, image replacement, preservation of referenced objects, aged orphan cleanup, deletion. |
| NuGet known-vulnerability scan including transitive packages | No vulnerable packages reported by the configured sources. This is not a container/OS security audit. |
| Full Release container build and startup | Succeeded; Caddy frontend/API/image route and startup readiness exercised. |
| Browser creation and composition | Local synthetic PNG import, zone addition and movement, save, caption rendering and PNG clipboard payload confirmed. Retested import/save/copy after replacing SkiaSharp. |
| Browser export | Download completed; clipboard content inspected as `image/png`. |
| Browser presentation | French/English switching, light/dark switching and 390-pixel viewport checked; no horizontal overflow observed. |
| Persistence | Existing catalogue and images remained available after server container recreation. |
| Launch scripts | Windows PowerShell invocation exercised for complete stack and host-debug dependencies. |

## Limits of the evidence

- No execution or control of Rider was performed after the user revoked that permission. The shared configuration files require a manual IDE discovery/launch/debug check.
- No full backup archive/restore rehearsal, production rollout, Podman run, load test or accessibility audit was performed.
- Browser checks used the available Chromium-based in-app browser; Firefox/Safari and mobile physical devices were not tested. Native JPEG/WebP source decoding is implemented but the final replacement-path smoke test used PNG.
- Coverage percentage was not collected; the test count does not establish the repository's indicative coverage target.
- Template deletion and orphan recovery were exercised through the real integration chain; a browser-confirmed destructive deletion was not used for the final visual smoke test.
- The browser enforces source dimensions after its native decoder loads the image. Server-side normalized PNG dimensions are checked before decoding. No original full-resolution image is retained.
- The public `/health` endpoint confirms initialized startup, not continuous PostgreSQL/S3 availability.

The local database contains synthetic test templates from the smoke checks; they are ordinary editable templates, not a production seed mechanism. The user's supplied reference image was not uploaded or redistributed. Captures in ignored `LOCAL/` are local evidence, not runtime assets.

## Delivery commits

- `ce3bef3` — .NET 10 solution and API contracts.
- `f1ae254` — persistent template lifecycle and cross-store recovery.
- `e226d2c` — replace SkiaSharp with managed bounded PNG validation and codec tests.
- `ed9cea3` — bilingual responsive Blazor studio, browser rendering and frontend state tests.
- `72f9b99` — persistent container stack, shared launch profiles and retained dependency notices.
- `353d195` — startup, configuration, decisions, recovery procedure and verification evidence.

These are local commits for human review; no remote push or merge is part of the delivery.

A final startup-script check exposed a Windows PowerShell localhost resolution delay exceeding the original two-second probe timeout. The script now probes the configured IPv4 bind address directly with a five-second timeout; the complete Windows PowerShell startup passed after that correction (exit code 0, Ready: http://localhost:8080).
