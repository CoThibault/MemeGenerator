# Data and migrations

Persistence representations and explicit mappings follow [architecture](architecture.md#data-representations). Confine DBOs to the database component.

Before the first released or distributed version that requires deployed databases to be preserved, keep one initial migration and update it as the model evolves. Assume a fresh database or compatible prefilled data; do not accumulate incremental migrations during this phase. This policy does not authorize resetting or deleting anyone's data. If an existing database is incompatible, establish a preservation or explicitly authorized transformation plan.

Once a version is released or distributed with databases to preserve, freeze existing migrations. Append subsequent migrations and retain their history so deployed databases can be upgraded without losing data.

Migration execution is an environment/deployment decision. Destructive transformations require explicit authorization. Coordinate persistence and external storage failures without assuming that an ambiguous response means no write occurred. Project-specific recovery decisions belong in project documentation.
