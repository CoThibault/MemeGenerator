# Frontend responsibilities

Use views and ViewModels for presentation, state, and interactions. They pass action parameters to interfaced frontend services. Neither a view nor a ViewModel sends HTTP requests, including a Blazor `@code` block.

Use a predictable action path:

```text
View / ViewModel -> frontend service -> dedicated API client -> API
```

Frontend services manipulate Models and coordinate actions. A dedicated API client encapsulates HTTP. Results return through the action path to update UI state. Local actions need not contact the server. Keep this pattern consistent across actions so behavior is easy to follow and debug.

Adapters and ViewModels have distinct scopes defined in [architecture](architecture.md#data-representations). Map at the relevant boundaries instead of reusing transport or persistence representations in presentation logic.

Select UI languages and fallback behavior per project; reusable rules do not impose a specific language pair. Keep user-facing text localizable. Apply the [error handling rules](operations.md#errors) and [context guidance](async.md) when updating UI state after asynchronous operations.
