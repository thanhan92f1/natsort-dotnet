# Contributing

Thanks for taking the time to contribute.

## Ground rules

* The library must stay allocation-free on its comparison path and keep the
  comparer laws (reflexive, antisymmetric, transitive). Changes to ordering
  rules need a test in `tests/NatSort.Tests` and must keep the property tests
  in `ComparerLawTests` green.
* Warnings are errors, nullable reference types are enabled, and the .NET
  analyzers run at `latest-recommended`.
* Keep the public API small. New options should be flags on
  `NaturalSortOptions` rather than new types.

## Building and testing

You need the .NET 8 SDK (or newer).

```sh
dotnet build tests/NatSort.Tests
dotnet test tests/NatSort.Tests
dotnet test tests/NatSort.Tests -p:LibraryTargetFramework=netstandard2.0
dotnet format src/NatSort/NatSort.csproj --verify-no-changes
```

Benchmarks:

```sh
dotnet run -c Release --project bench/NatSort.Benchmarks -- --filter '*'
```

## Pull requests

1. Fork, create a topic branch, keep commits focused.
2. Make sure CI is green (Linux, Windows, macOS on .NET 8 and 9, the
   netstandard2.0 test run, `dotnet format`, pack).
3. Add an entry under "Unreleased" in `CHANGELOG.md` for user-visible changes.
