# MemeGenerator

MemeGenerator is a planned application for creating reusable meme templates and rendering memes in the browser. It has no application authentication: users who can reach the application can manage everyone's templates through its API.

This repository currently contains design decisions and development guidance. Application implementation and deployment infrastructure have not started, so no executable setup commands are provided.

## Documentation

- [Agent entry point](AGENTS.md): mandatory workflow and task-based routing to reusable rules.
- [Requirements and governance](docs/project/requirements.md): V1 behavior, languages, review, and testing direction.
- [Project architecture](docs/project/architecture.md): components, storage, and access paths.
- [Deployment and open decisions](docs/project/deployment.md): deployment outline and choices still to resolve.
- [Generic examples](docs/examples/README.md): documented service and unit-test references, not application code.

## Configuration and secrets

Use ignored local plaintext secret files under `LOCAL/` initially, or GitLab/other CI/CD secret storage. The local-folder choice is intentionally simple; no vault is required. Example placeholder paths are `LOCAL/database-password.txt` and `LOCAL/object-storage-credentials.txt`; no real values or consuming configuration are supplied yet. The application does not currently load these paths. Document actual parameters, defaults, and file formats when implementation establishes them.

The authoritative rules for runtime injection, build credentials, and preventing browser/image exposure are in [configuration and secrets](docs/agent-rules/operations.md#configuration-and-secrets). The deployment outline remains [project-specific](docs/project/deployment.md).

## License

The repository uses the [MIT license](LICENSE), including its notice requirements. Third-party components retain their own licenses and obligations; follow the [dependency-selection rules](docs/agent-rules/dependencies.md).
