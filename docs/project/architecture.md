# Project architecture

This is the target architecture for MemeGenerator. Product behavior and access policy are defined in [requirements](requirements.md); unresolved operational choices are in [deployment](deployment.md).

## Selected components

| Responsibility | Selection |
| --- | --- |
| Language and server | C# / .NET 10 LTS; pinned versions in [deployment](deployment.md). |
| Frontend | Blazor WebAssembly, MudBlazor components and responsive layout. |
| Frontend hosting | Served by the .NET server. |
| API | ASP.NET Core Minimal API. |
| Template and text-zone metadata | PostgreSQL. |
| Template image objects | Open-source SeaweedFS with an S3-compatible interface. |
| Network entry | Caddy; platform Nginx terminates HTTPS in production. |

SeaweedFS is selected for a local and production trial; its pinned version is recorded in [deployment](deployment.md). PostgreSQL is explicitly selected and is not to be replaced merely because its license name differs from the preferred license names for new dependencies. Actual component versions, licenses, and relevant transitive obligations must be checked under [dependency rules](../agent-rules/dependencies.md).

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

In production, the browser connects to the platform Nginx over HTTPS, which forwards requests to Caddy over HTTP (see [Nginx integration](nginx.md)). In DEV, the browser connects directly to Caddy over HTTP. Caddy routes frontend and API requests to .NET. It routes the intended template-image reads directly to SeaweedFS so image bytes bypass .NET. These reads share the application origin through the bounded route defined in [deployment](deployment.md#networking-and-storage).

Expose only the object-read paths needed by the application, with no S3 writes, bucket listings, or administration interfaces. Image reads remain accessible to users who can reach the application. Caddy does not make these images private or provide application authentication.

PostgreSQL and SeaweedFS use a private container network. PostgreSQL is accessible to the backend; SeaweedFS is accessible to the backend and Caddy according to their needs. Storage credentials stay server-side and never reach the browser. Exact production network restrictions remain a deployment decision.

## Mutation and consistency

All creates, updates, and deletes pass through the backend API. The browser never writes directly to S3. Image validation occurs at the boundary/chain entry. The backend orchestrator coordinates metadata and zone persistence in PostgreSQL with image objects in SeaweedFS, delegating validation and mutation to their respective components.

Design consistency handling and orphan cleanup for failed template creation before implementation of that chain. A database commit can succeed even when its response is ambiguous: blindly deleting an object after such a failure is not a safe recovery guarantee. The implemented recovery strategy is defined in [implementation decisions](implementation.md#implementation-mechanisms).

Template images persist in object storage; generated output follows the browser-only behavior in [requirements](requirements.md#v1-behavior). Updates use last-write-wins; no optimistic version scheme is provided.
