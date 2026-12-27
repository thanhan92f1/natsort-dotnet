# Changelog

All notable changes to this project are documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

### Added

- `NaturalSort.Compare(ReadOnlySpan<char>, ReadOnlySpan<char>, StringComparison, NaturalSortOptions)`:
  allocation-free natural comparison with arbitrarily long digit runs,
  leading-zero tie-break, ordinal or culture-aware text and Unicode digits.
- `NaturalStringComparer` implementing `IComparer<string?>` and
  `IComparer<ReadOnlyMemory<char>>`, with cached instances for every
  `StringComparison`.
- `NaturalSortOptions.IgnoreWhitespace` and `NaturalSortOptions.AsciiDigitsOnly`.
- LINQ helpers `OrderByNatural`, `OrderByNaturalDescending`, `ThenByNatural`
  and `ThenByNaturalDescending`.
- BenchmarkDotNet project comparing against the common Regex padding
  approach; CI runs it with the short job and posts results to the job summary.
- Targets net8.0 and netstandard2.0.
