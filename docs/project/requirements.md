# Product requirements and governance

Validated design decisions, recorded on 25 October 2026. This documentation is a plan, not a claim that the application exists.

## V1 behavior

MemeGenerator provides two workflows:

1. Supply an image and place and resize text zones to create a reusable template.
2. Select a template, optionally enter text in each zone, see a live preview, render the image in the browser, and copy it to the clipboard. Zones may remain empty.

Text uses a common thick, angular meme style with white fill and a thin black outline. The exact font remains undecided. Text wraps and shrinks automatically to fit its zone; the user may shorten it if the result becomes unreadable.

Output has moderate resolution; exact dimensions and size limits remain open. Generated memes are not stored on the server. Template images and metadata are persisted as described in [architecture](architecture.md).

Duplicate-image detection is outside V1 and may be considered later. UI text supports French and English, with English as fallback. The repository-wide language rule is in [AGENTS.md](../../AGENTS.md#mandatory-work-protocol).

## Access policy

There is no application authentication or per-owner protection. All users who can reach the application can create, read, update, and delete everyone's templates through the API. Published template-image reads are accessible to those users. Internal storage credentials do not create application user accounts.

## Governance

The user is the human reviewer for every change. Automated agent or pipeline security/rule reviews are a future option, not enabled initially. `main` is the project's principal branch; normal work follows the work-branch protection in [AGENTS.md](../../AGENTS.md#mandatory-work-protocol). Future principal branch names must be agreed with the user.

The frontend and backend belong in the same solution when implementation begins; no solution scaffolding is created by this documentation task. Component/project boundaries follow the [architecture rules](../agent-rules/architecture.md).

## Initial integration direction

When the creation chain exists, exercise real template/image creation and configuration checks using Testcontainers with PostgreSQL and SeaweedFS. Do not mock intermediate components. Temporary test instances do not replace persistent deployed storage. Unit/integration organization and execution agreements follow [testing](../agent-rules/testing.md).
