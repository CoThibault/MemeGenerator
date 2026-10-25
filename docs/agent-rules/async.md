# Asynchronous operations and cancellation

Use async contracts only for real asynchronous operations and propagate them through callers. Do not introduce artificial async interfaces when all existing production implementations are synchronous wrappers using `Task.CompletedTask` or `Task.FromResult`. Completed tasks in mock setups simulate a dependency and are permitted.

Production async methods end in `Async`. Await almost every asynchronous call explicitly. No fire-and-forget operations are allowed. The only tolerated, discouraged omission of `await` is a public service entry directly returning a private async method's task when it is that private method's sole caller, and doing so does not change behavior, exception handling, or resource lifetime. Reevaluate this exception as soon as another caller appears. Test naming follows [testing](testing.md#structure-and-names).

Every supported `await` explicitly uses `ConfigureAwait(false)` by default. Use `ConfigureAwait(true)` when the continuation requires the captured context. `false` does not force a thread switch, and an async operation can complete synchronously. `true` preserves the available current context; it cannot recover context already lost. A context does not always correspond to one physical thread.

Propagate `CancellationToken` through operations that support it. Check cancellation at entry, after potentially long preparation, and before a write. Once a mutation returns a confirmed result, do not check cancellation again and incorrectly report that the completed action was aborted. Maintain consistency when interruption occurs; cancellation or a failed response does not prove that a remote write did not happen.

Log durations of external operations according to [operations](operations.md#logging). Keep timeouts and applicable input-size limits configurable; project values must be decided separately. Use async where necessary, not everywhere.
