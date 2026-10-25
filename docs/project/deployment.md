# Deployment outline and open decisions

This is a documentation-only production outline to customize when deployment is requested. No actual containers, infrastructure configuration, provider, VPS, or pipeline are selected or implemented here.

## Deployment outline

Development uses Docker Desktop. Deployment must remain compatible with Docker or Podman, without requiring a proprietary paid edition. This does not remove license or usage obligations for the tools and components actually used.

Support both one local workstation and a shared network server using the [same component architecture](architecture.md). A workstation may serve real usage, not just development. Configure addresses, networking, and storage for the environment. Caddy is the entry point; detailed access paths and private-network rules are authoritative in [architecture](architecture.md#request-paths).

Plan persistent volumes and backups for PostgreSQL data and SeaweedFS image data and metadata. Recovery must account for consistency across the two stores. Backup schedule, retention, restore procedure, and recovery verification are not yet fixed. Temporary Testcontainers instances support the [integration scenario](requirements.md#initial-integration-direction), not production persistence.

Use the [README configuration alternatives](../../README.md#configuration-and-secrets) and [operations rules](../agent-rules/operations.md) when implementing environment configuration, secrets, error handling, logging, and deployment. No log-rotation or retention settings are fixed yet.

## Open decisions

- Exact recent .NET LTS version, verified at implementation; pinned SeaweedFS trial version and other component versions.
- Exact font, output dimensions, and moderate-resolution target.
- Image size limits, image-validation criteria, and sensible external-operation timeouts.
- Detailed object-read routes, same-origin setup, and restriction to required objects.
- Consistency, ambiguous-write recovery, and orphan-cleanup strategy for template mutations.
- Persistent volume layout, data/metadata backups, retention, restoration, and recovery checks.
- Production network constraints, addresses, TLS, and hosting configuration for the actual environment.
- Configuration parameter names, defaults, secret-file formats, and runtime loading mechanisms.
- Log rotation and retention; any future logging platform is optional.
- Actual versions' license and transitive-dependency checks.

The reusable coding rules are now recorded under [agent rules](../../AGENTS.md#task-routing). This replaces the earlier design note's deferred discussion of those rules; no application implementation is implied.
