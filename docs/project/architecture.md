# Project architecture

This is the target architecture for MemeGenerator. Product behavior and access policy are defined in [requirements](requirements.md); unresolved operational choices are in [deployment](deployment.md).

## Selected components

| Responsibility | Selection |
| --- | --- |
| Language and server | C# with a recent .NET LTS; verify the exact version at implementation. |
| Frontend | Blazor WebAssembly, responsive HTML and Tailwind. |
| Frontend hosting | Served by the .NET server. |
| API | ASP.NET Core Minimal API. |
| Template and text-zone metadata | PostgreSQL. |
| Template image objects | Open-source SeaweedFS with an S3-compatible interface. |
| Network entry | Caddy. |

SeaweedFS is selected for a local and production trial; its version must be pinned later. PostgreSQL is explicitly selected and is not to be replaced merely because its license name differs from the preferred license names for new dependencies. Actual component versions, licenses, and relevant transitive obligations must be checked under [dependency rules](../agent-rules/dependencies.md).

## Request paths

```text
Browser
   |
   v
 Caddy
   |-- Frontend / API ------------> .NET server
   |                                  |-- PostgreSQL
   |                                  `-- SeaweedFS (internal S3 access)
   `-- Required object reads -----> SeaweedFS
```

Caddy routes frontend and API requests to .NET. It routes the intended template-image reads directly to SeaweedFS so image bytes bypass .NET. Ideally these reads share the application's browser origin; the exact routing remains to be designed.

Expose only the object-read paths needed by the application, with no S3 writes, bucket listings, or administration interfaces. Image reads remain accessible to users who can reach the application. Caddy does not make these images private or provide application authentication.

PostgreSQL and SeaweedFS use a private container network. PostgreSQL is accessible to the backend; SeaweedFS is accessible to the backend and Caddy according to their needs. Storage credentials stay server-side and never reach the browser. Exact production network restrictions remain a deployment decision.

## Mutation and consistency

All creates, updates, and deletes pass through the backend API. The browser never writes directly to S3. Image validation occurs at the boundary/chain entry. The backend orchestrator coordinates metadata and zone persistence in PostgreSQL with image objects in SeaweedFS, delegating validation and mutation to their respective components.

Design consistency handling and orphan cleanup for failed template creation before implementation of that chain. A database commit can succeed even when its response is ambiguous: blindly deleting an object after such a failure is not a safe recovery guarantee. The exact recovery strategy is still open.

Template images persist in object storage; generated output follows the browser-only behavior in [requirements](requirements.md#v1-behavior). No optimistic concurrency or version scheme has been selected; illustrative examples do not establish such a requirement.
