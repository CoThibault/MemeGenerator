# V1 implementation decisions

Approved on 25 October 2026. This document supplements the product requirements; it does not redefine the reusable development rules.

- Use the installed .NET SDK 10.0.100, pinned in global.json. Runtime security patch updates remain an operational requirement before production exposure.
- Run builds and unit tests after functional blocks, real Testcontainers integration tests when the creation chain exists, and final container/browser checks. Report any checks that cannot run.
- Create, search, paginate, rename, edit zones, replace images (resetting zones), and delete templates with confirmation. Zones have labels and order, without saved meme text.
- Accept static JPEG, PNG and WebP up to 10 MiB and 20 megapixels. Generated PNG output has a maximum long edge of 500 pixels, never enlarged. Offer download alongside clipboard copy.
- Use English default .resx resources and French translations. Detect browser language initially and persist explicit language/theme choices.
- Provide a common solution and shared Rider 2026.2.1 configurations for a complete container stack and host debugging with container dependencies.
- Reference image supplied by the user is visual guidance only; it is not redistributed or seeded.
- Local commits are authorized; push, merge and publication are not. The user reviews every change.

## Implementation mechanisms

Tailwind uses its official standalone CLI, without Node/npm. External .NET libraries use NuGet.

Additional storage recovery, configuration and dependency decisions will be recorded here as implementation establishes them.

Npgsql under the PostgreSQL license is explicitly approved. Impact is requested from the user's installed fonts; no font file is redistributed. A visible warning accompanies the system fallback when Impact is absent.

All mutations and cleanup share a PostgreSQL advisory lock. Immutable object keys are durably registered before upload. Metadata and ordered zones commit in one database transaction. Failed or ambiguous writes leave the registered object in place. A worker removes registered objects older than one hour only after checking under the same lock that no template references them. Deletes remove metadata first; obsolete objects are reclaimed asynchronously. Writes are not automatically retried. This prioritizes data preservation over immediate space recovery.
