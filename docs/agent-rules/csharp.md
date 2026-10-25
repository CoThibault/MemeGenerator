# C# conventions

## Naming and method responsibilities

Choose meaningful class, interface, method, field, and variable names based on purpose, context, and unit. Judge the readability of the full call: the receiver provides context, so the method should avoid repeating it unnecessarily. For example, `myRepository.UpdateAsync(model, cancellationToken)` already identifies the repository role.

Use explicit directional mapping names where applicable: `ToModelFromDto`, `ToModelFromAdapter`, `ToAdapterFromModel`, `ToDtoFromModel`, `ToDboFromModel`, and `ToModelFromDbo`. For example, `myMapper.ToModelFromDto(dto)` makes the conversion clear. Representation definitions live in [architecture](architecture.md#data-representations).

Keep methods small and focused. An orchestrator may perform several sequential actions by delegating isolated responsibilities to components. A component specifically responsible for updating does not also validate. The outer orchestrator loads required context, validates, then calls the update service with already valid inputs.

Validate at the entry to a chain or at an external boundary. In controlled internal code, callers fulfill contracts: do not repeat defensive null guards at every layer. Meaningful functional failures such as missing data or conflicts remain explicit; they are not redundant defensive checks.

## Member spacing

Separate consecutive members of classes and interfaces with one blank line, including constructors, methods, properties, events, and nested types. Consecutive fields may remain grouped without blank lines; separate the field group from the following member with one blank line.

Place the separator before the member's XML documentation and attributes. Keep that documentation, the attributes, and the declaration together without intervening blank lines. Do not add a blank line between a type's opening brace and its first member or between its last member and the closing brace. Apply the same spacing to other type bodies, C# members in Razor files, tests, and documentation examples.

## Method bodies

Every implemented method, including local functions, uses a statement body: a brace-delimited block of statements. Do not use expression-bodied methods (`=> expression`), even for a single statement or a simple forwarding call. Constructors follow the same rule. Use `return` when returning a value, and preserve existing asynchronous behavior and `ConfigureAwait` choices.

This convention applies to production code, tests, C# methods in Razor files, and documentation examples. Interface signatures, abstract declarations, and other declarations without an implementation remain bodyless where required by their contract. Lambdas and properties are outside this method-body rule.

## Accessibility

Top-level classes, interfaces, records, structs, and enums are `internal` by default. Use `public` only for a required exposure boundary, such as consumption from another production assembly or a framework requirement. Nested types are `private` by default; widen their accessibility only when required. Only nested types can be `private`.

Test access is not a reason to make production types public. Use `InternalsVisibleTo` for the relevant test assembly. When NSubstitute proxies internal contracts, also grant access to `DynamicProxyGenAssembly2` in the assembly declaring those contracts. Do not grant friend access to production assemblies merely to avoid defining a public boundary.

Methods and constructors use only `public`, `private`, or `protected`; do not use `internal`, `protected internal`, or `private protected`. A public member remains bounded by its containing type's accessibility. Interface members retain their implicit public accessibility; explicit interface implementations use the C# syntax without an accessibility modifier.

## Types and contracts

Inject behavioral dependencies through interfaces. Simple data-only records without logic need no interfaces. For rich data objects with many fields, consider interfaces so tests can configure only relevant properties. Do not require records everywhere: records are not inherently deeply immutable, and collection equality is not automatically structural.

Use `Array.Empty<T>()` or `Enumerable.Empty<T>()` for empty arrays/enumerables, rather than `[]` or newly allocated empty collections. Automate formatting using the project's agreed tooling; do not invent formatting tooling or settings for unrelated tasks.

## Production documentation

Production classes/interfaces and method contracts have XML documentation describing their role, parameters, return values where applicable, and expected exceptions. Standalone types and methods own their documentation. Implementations use `<inheritdoc />` to inherit contract documentation, including the class/interface description. Constructors document their own purpose and parameters.

A `<summary>` may span lines. Each `<param>`, `<returns>`, and `<exception>` tag, its content, and its closing tag must fit on one line. Ordinary comments explain choices and constraints rather than paraphrasing code. Tests have an explicit [documentation exception](testing.md#structure-and-names).

See the coherent [service example](../examples/MyService.cs) for documentation and dependency injection, and [async rules](async.md) when operations are asynchronous.
