# API boundary

Prefer Minimal APIs. Routes perform HTTP binding and boundary work, map incoming DTOs to Models, and directly call an interfaced service. Do not put business logic in routes or pass DTOs directly into internal service logic. Keep HTTP types and binding attributes at the transport boundary, outside independent core components.

Share API contracts appropriately according to [architecture](architecture.md). Generate API documentation from code as its single source of truth rather than maintaining a parallel contract manually.

## Binding

Use explicit binding sources where appropriate:

| Attribute | Source |
| --- | --- |
| `[FromServices]` | Injected service |
| `[FromRoute]` | Route value |
| `[FromQuery]` | Query string |
| `[FromBody]` | Request body |
| `[FromHeader]` | Header |
| `[FromForm]` | Form data |
| `[AsParameters]` | Group of parameters whose members specify their binding sources |

Group request data starting at three request parameters (more than two). Injected services do not count toward this threshold. The grouping attribute is `[AsParameters]`, not `FromParameters`. Grouping is not validation. Special framework types such as `CancellationToken` use native binding; do not require invalid source attributes for them.

Apply validation at the boundary or chain entry as described in [C# responsibilities](csharp.md#naming-and-method-responsibilities). Error responses follow [operations](operations.md#errors).
