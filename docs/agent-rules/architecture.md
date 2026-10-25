# Architecture and boundaries

Separate independent responsibilities, limit dependencies, and make components reusable without pulling in the whole application. No fixed Domain/Application/Infrastructure/API project hierarchy is required. Choose project boundaries for actual responsibilities, not prescribed names.

Maintain a single source of truth for every contract, rule, and definition. Share genuinely common contracts and utilities where useful, without creating a giant shared project coupled to everything.

## Data representations

Distinct representations isolate changes between responsibilities:

| Representation | Responsibility |
| --- | --- |
| DTO | API contract, shareable between front and back. |
| Model | Internal application/business data, independent of HTTP and persistence. |
| DBO | Persistence representation, confined to the database component. |
| Adapter | Small object presented in a view. |
| ViewModel | Page-level or larger presentation scope, state, and interactions. |

Map explicitly at boundaries. An API change must not require a database change merely because the same type was reused across layers. See [mapping names](csharp.md#naming-and-method-responsibilities). These definitions do not mandate particular project or folder names.

Behavioral dependencies are injected through interfaces so they can be isolated and substituted. See [C# contracts](csharp.md#types-and-contracts) for data-only and rich data objects, and [frontend](frontend.md) for the presentation action path.
