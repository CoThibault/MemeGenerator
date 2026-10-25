# Testing

Use xUnit and NSubstitute. Unit tests are mandatory with implementation work. Prepare them alongside the code and prepare integration tests when the complete chain becomes available; there is no universal front-first or back-first order. Agree execution timing per request through the [work protocol](../../AGENTS.md#mandatory-work-protocol).

Each unit test performs one action and verifies one expected behavior or outcome. Isolate injected behavioral dependencies with mocks; rich input data may be mocked as appropriate, while simple real records and values are fine. Unit tests must not become integration chains.

Keep unit and integration tests in separate projects. Integration tests exercise real complete chains without mocking intermediate components. Project-specific scenarios belong in project documentation.

Aim for roughly 70–80% meaningful functional coverage as guidance, not an absolute gate. Do not demand 100% coverage or pad the suite with meaningless tests.

## Structure and names

Follow the [C# accessibility rules](csharp.md#accessibility) for test access to production types and generated mocks. Test classes and test methods remain public when required by the test framework (including the current xUnit v2 discovery/analyzer contract); this does not justify public production types.

Use Arrange, Act, Assert blocks. Keep common dependencies, mocks, the service under test, default data, and common setup in instance fields and the test-class constructor. Keep scenario-specific setup in the test body and make decisive inputs visible there. xUnit creates a fresh test-class instance per test; do not accidentally share mutable mocks through fixtures.

Name classes `ComponentUnderTestTests`. The field containing the service under test is always `_sut`. Do not add XML descriptions to test classes, constructors, or test methods; this is the exception to production XML documentation.

Names follow exactly `MethodUnderTest_ExpectedBehavior_When_Condition` or `MethodUnderTest_ExpectedBehavior_Given_Condition`. For example: `UpdateAsync_ReturnsRepositoryResult_When_RepositoryCompletes`. Do not use literal `DoesReturn`. Keep `Async` in the first segment if it belongs to the method being tested; do not add a separate `Async` suffix to the test name. xUnit supports both synchronous and asynchronous tests.

Parameterized tests cover different datasets for the same behavior. Separate distinct behaviors or outcomes into individually named tests. Ensure every dataset is identifiable in IDE and CI output.

## Assertions and examples

Choose decisive assertions that cannot accidentally pass because of mock defaults. The [reference test](../examples/MyServiceTests.cs) checks the exact expected reference returned by a configured repository, so an unconfigured default result cannot pass. This verifies identity forwarding, not deep equality.

The [C# empty-value convention](csharp.md#types-and-contracts) also applies to tests. Mock `Task.FromResult` setup is simulation, not a production recommendation to fabricate asynchronous work. See the [examples index](../examples/README.md) for the reference's deliberate scope.
