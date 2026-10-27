# V1 implementation decisions

Approved on 25 October 2026. This document supplements the product requirements; it does not redefine the reusable development rules.

- Use the installed .NET SDK 10.0.100, pinned in global.json. Runtime security patch updates remain an operational requirement before production exposure.
- Run builds and unit tests after functional blocks, real Testcontainers integration tests when the creation chain exists, and final container/browser checks. Report any checks that cannot run.
- Create, search, paginate, rename, edit zones, replace images (resetting zones), and delete templates with confirmation. Zones have labels and order, without saved meme text.
- Accept static JPEG, PNG and WebP up to 10 MiB and 20 megapixels. Generated PNG output has a maximum long edge of 500 pixels, never enlarged. Offer download alongside clipboard copy.
- Use English default .resx resources and French translations. Detect browser language initially and persist explicit language/theme choices.
- Provide a common solution and a single Docker Compose startup path. Compose owns local configuration initialization, storage readiness, and complete application startup. A shared native Rider Docker Compose configuration delegates to that file; legacy .NET launch profiles, PowerShell startup scripts, and the host-debug override remain removed.
- Reference image supplied by the user is visual guidance only; it is not redistributed or seeded.
- Local commits are authorized; push, merge and publication are not. The user reviews every change.

## Implementation mechanisms

MudBlazor 9.11.0 supplies UI components, responsive layout utilities and light/dark themes through NuGet. Tailwind and its build script are removed. Custom styles are limited to canvas sizing, visibility and pointer behavior, plus wrapping long selected-file names; branding uses the MudBlazor theme. System fonts are used without external font requests. MudBlazor is MIT-licensed; its net10.0 dependencies resolve to the existing Microsoft 10.0.13 packages under MIT. See the retained third-party notices.

Additional storage recovery, configuration and dependency decisions will be recorded here as implementation establishes them.

Npgsql under the PostgreSQL license is explicitly approved. Impact is requested from the user's installed fonts; no font file is redistributed. A visible warning accompanies the system fallback when Impact is absent.

All mutations and cleanup share a PostgreSQL advisory lock. Immutable object keys are durably registered before upload. Metadata and ordered zones commit in one database transaction. Failed or ambiguous writes leave the registered object in place. A worker removes registered objects older than one hour only after checking under the same lock that no template references them. Deletes remove metadata first; obsolete objects are reclaimed asynchronously. Writes are not automatically retried. This prioritizes data preservation over immediate space recovery.

SkiaSharp and its native dependency license exception were rejected. The final implementation uses browser-native JPEG/PNG/static-WebP decoding and resizing, then sends a bounded static PNG to the API. The server independently checks PNG chunk boundaries/checksums, animation markers and dimensions before decoding with StbImageSharp 2.30.16 under its MIT alternative; System.IO.Hashing 10.0.13 supplies CRC-32. It re-encodes metadata-free RGBA PNG using .NET compression. The API therefore accepts normalized PNG only, while the UI accepts the three source formats. Original full-resolution images are not retained. Browser pixel-limit validation happens after browser decoding; the server rejects dimensions above 500 before decoding untrusted input.

Application startup no longer depends on Rider or PowerShell launch scripts. Rider remains available for editing, building, and testing the solution.

The schema has separate image-object registry, template and ordered text-zone tables. Browser adapters carry editable captions, selection and status; these do not become persistence columns or API DTO fields. API contracts are in a separate project. The frontend service delegates HTTP operations to its dedicated API client.

The frontend service delegates native browser operations to `IStudioBrowser`. Its `StudioBrowser` implementation owns JavaScript interop, callback references and translation of browser failures to application errors. Canvas interactions reach presentation state through `IStudioCanvasEvents`; neither the frontend service nor the ViewModel depends on JavaScript interop types. Image decoding, canvas drawing and pointer tracking remain together in the browser module.
