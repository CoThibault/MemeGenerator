# Agent entry point

## Mandatory work protocol

1. Read this file first, then load only the modules relevant to the requested task using the table below. Follow relevant links when a definition or contract is needed; do not read every document by default.
2. Stay within the user's explicitly requested scope. Do not add opportunistic refactors or unrelated work.
3. Before editing, establish the verification scope (build/tests now or at a later milestone), commit expectations, and push expectations if the request leaves them unspecified. Explain known verification limits before changes. Do not ask again for actions already authorized.
4. Verify the branch and working tree before work; preserve unrelated changes. Work on a work branch by default, never directly on a principal branch or push to it without explicit authorization. Principal branch names must be agreed with the user per project; `main` and `develop` are examples, not a universal list.
5. Every change requires human review. Follow the project's reviewer and branch settings in [project governance](docs/project/requirements.md#governance). Automated agent or pipeline reviews may be proposed for new projects; they are not implicitly enabled.
6. Maintain one authoritative location per rule, contract, and definition; cross-link instead of duplicating. Code, identifiers, comments, and documentation are English. User-facing languages are a project decision.

## Task routing

| Task | Read |
| --- | --- |
| Responsibilities, boundaries, shared types, mappings | [Architecture](docs/agent-rules/architecture.md) |
| C# implementation, naming, contracts | [C#](docs/agent-rules/csharp.md) |
| Async operations, cancellation | [Async](docs/agent-rules/async.md) |
| Unit/integration tests | [Testing](docs/agent-rules/testing.md) |
| HTTP endpoints, binding, API contracts | [API](docs/agent-rules/api.md) |
| UI, presentation state, client actions | [Frontend](docs/agent-rules/frontend.md) |
| Database representation, migrations | [Data](docs/agent-rules/data.md) |
| Configuration, secrets, errors, logging, deployment | [Operations](docs/agent-rules/operations.md) |
| Choosing or updating a dependency | [Dependencies](docs/agent-rules/dependencies.md) |
| Service/test reference examples | [Examples](docs/examples/README.md), plus the relevant rules above |
| Product behavior or project constraints | [Requirements](docs/project/requirements.md) |
| Project components and access paths | [Project architecture](docs/project/architecture.md) |
| Project deployment or unresolved choices | [Deployment and open decisions](docs/project/deployment.md) |
