# Generic reference examples

- [MyService.cs](MyService.cs) defines all domain records, dependency interfaces, and the service used by the example.
- [MyServiceTests.cs](MyServiceTests.cs) shows one isolated unit test with xUnit and NSubstitute.

These C# files are documentation, not application implementation or a runnable solution. No build configuration, production repository implementation, or real resource is supplied. They are intentionally independent of any product domain. The test references the types in `MyService.cs` and the named test libraries; no additional domain definitions are assumed.

The example demonstrates synchronous preparation followed by an actually asynchronous repository contract, token propagation, and forwarding the confirmed result. The update input is already valid under the caller's contract. Validation belongs to an outer boundary/orchestrator, not this update service. There is deliberately no cancellation check after the repository confirms the write.

`Assert.Same` verifies exact result-reference forwarding, not deep equality. The explicit mock result prevents a default mock response from passing. `Task.FromResult` appears only in mock configuration to simulate a completed operation. The test is one behavioral reference, not a complete suite for every contract. Neither file is executed as part of this documentation task.

The internal example types follow the [accessibility rules](../agent-rules/csharp.md#accessibility). If placed in separate production and test assemblies, configure friend access for the test assembly and `DynamicProxyGenAssembly2` as described there. The test class remains public for xUnit discovery.

Authoritative rules: [C#](../agent-rules/csharp.md), [async](../agent-rules/async.md), and [testing](../agent-rules/testing.md).
