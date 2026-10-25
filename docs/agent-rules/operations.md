# Operations

## Configuration and secrets

Keep configuration outside code, separate by environment, and document parameters and defaults as they are introduced. Never commit secrets. Initially, a simple ignored local folder containing plaintext secret files is acceptable; use only placeholders in tracked examples. Document local-file and GitLab/other CI/CD secret-storage alternatives in the project README. No vault is required.

Supply runtime server secrets at startup or deployment, never inside browser-delivered frontend assets or container images. Any build credentials are scoped only to the build step. Do not confuse server runtime configuration with public client configuration.

## Errors

Represent expected functional failures as explicit results. Handle unexpected exceptions centrally. API errors use Problem Details with a stable code and diagnostic reference; the frontend translates the code into a readable localized message and preserves entered data. Do not silently swallow errors or automatically retry writes in ways that may duplicate them.

Log each unexpected failure once at the responsible central handler, with its operation, diagnostic reference, exception, and stack. Use structured English logs without secrets, images, or user content. Normal cancellation and invalid input are not automatically technical errors.

## Logging

Use native `ILogger<T>`. Containers emit structured JSON console logs; readable output is optional for local development. Default application logging to Information and noisy technical categories to Warning, with configurable levels.

| Level | Use |
| --- | --- |
| Debug / Trace | Targeted diagnostics |
| Information | Normal operational events |
| Warning | Recoverable or degraded operation |
| Error | An operation actually failed |
| Critical | The service is unusable |

Log external-operation durations without leaking content. Keep sensible timeouts and applicable image-size limits configurable; concrete values are project decisions. Configure log rotation and retention through hosting settings. No logging platform is mandated.

## Deployment and recovery

Support either a single local machine or a shared network server with the same container architecture and configurable addresses, networks, and storage. Local deployment can be real usage, not only development. Do not assume a VPS, provider, or CI/CD pipeline.

Keep production documentation and configuration skeletons adaptable until actual infrastructure is requested. Plan persistent storage, backups of data and metadata, and recovery procedures. Infrastructure implementation is a separate authorized scope. Migration policy lives in [data](data.md).
