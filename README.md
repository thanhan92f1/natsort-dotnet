# NatSort

[![CI](https://github.com/thanhan92f1/natsort-dotnet/actions/workflows/ci.yml/badge.svg)](https://github.com/thanhan92f1/natsort-dotnet/actions/workflows/ci.yml)

Cross-platform, allocation-free **natural sort order** for .NET:
`file2` sorts before `file10`.

```csharp
using NatSort;

string[] files = ["file10.txt", "file2.txt", "File1.txt"];

files.OrderByNatural();                                     // File1, file2, file10 (ordinal)
files.OrderByNatural(StringComparison.OrdinalIgnoreCase);   // File1, file2, file10
Array.Sort(files, NaturalStringComparer.InvariantCulture);  // any IComparer<string> API
int c = NaturalSort.Compare("v1.2.10", "v1.10.0");         // -1; spans, no allocation
```

## Why

"Natural sort order in C#" is one of the most viewed .NET questions on Stack
Overflow ([question 248603](https://stackoverflow.com/questions/248603)). The
popular answers either P/Invoke `StrCmpLogicalW` from `shlwapi.dll`, which only
exists on Windows (and whose exact rules differ between Windows versions), or
build a comparer around `Regex` that allocates on every comparison and breaks
on digit runs longer than its padding or than `int`/`long` (see also
[question 3717132](https://stackoverflow.com/questions/3717132), "writing a
better natural sort"). .NET 10 adds `CompareOptions.NumericOrdering`, but only
for culture-aware comparisons and only on .NET 10 or later.

NatSort is a small managed implementation that runs anywhere .NET runs
(net8.0 and netstandard2.0), does not allocate while comparing, and has a
precisely documented, total ordering that is checked by property-based tests.

## Install

The package is not published to nuget.org (yet). Download `NatSort.<version>.nupkg`
from the [releases page](https://github.com/thanhan92f1/natsort-dotnet/releases),
check it against `SHA256SUMS`, and add the folder as a package source:

```sh
dotnet nuget add source /path/to/folder --name natsort-local
dotnet add package NatSort --version 0.1.0
```

The package includes XML docs, Source Link and a `.snupkg` symbol package.

## Usage

### Comparer

```csharp
var comparer = NaturalStringComparer.OrdinalIgnoreCase;   // cached instance
list.Sort(comparer);
var set = new SortedSet<string>(comparer);

// Custom combination
var c = new NaturalStringComparer(
    StringComparison.CurrentCulture,
    NaturalSortOptions.IgnoreWhitespace | NaturalSortOptions.AsciiDigitsOnly);
```

`NaturalStringComparer` implements `IComparer<string?>` and
`IComparer<ReadOnlyMemory<char>>`. Ready-made instances exist for all six
`StringComparison` values: `Ordinal`, `OrdinalIgnoreCase`, `CurrentCulture`,
`CurrentCultureIgnoreCase`, `InvariantCulture`, `InvariantCultureIgnoreCase`.

### Spans

```csharp
ReadOnlySpan<char> a = path1.AsSpan(start, length);
int r = NaturalSort.Compare(a, b, StringComparison.Ordinal, NaturalSortOptions.None);
```

The static method lives on `NaturalSort` rather than on the comparer so that
`NaturalStringComparer.Compare(string, string)` (instance) and the span
overload never compete in overload resolution.

### LINQ

```csharp
var ordered = people
    .OrderByNatural(p => p.LastName, StringComparison.CurrentCultureIgnoreCase)
    .ThenByNatural(p => p.Street)
    .ToList();

var newestFirst = files.OrderByNaturalDescending();
```

`OrderByNatural`, `OrderByNaturalDescending`, `ThenByNatural` and
`ThenByNaturalDescending` are lazy and stable, like their `Enumerable`
counterparts.

## Ordering rules

1. Each string is split into **segments**: maximal runs of decimal digits
   (numbers) and maximal runs of anything else (text).
2. Segments are compared left to right; the first difference decides.
   A string that runs out of segments sorts first (`"a" < "a1"`), and a number
   sorts before text (`"a1" < "ab"`).
3. **Numbers** are compared by value without converting them to an integer type,
   so a 500-digit run is fine: leading zeros are skipped, more significant
   digits means larger, equal lengths compare digit by digit.
4. **Text** is compared with the chosen `StringComparison` (ordinal by default).
5. If all segments are equal, the first number that was written differently
   breaks the tie: fewer leading zeros first (`"1" < "01" < "001"`), then the
   digit characters themselves (mixed scripts). This happens only after
   everything else, so `"a01b" < "a1c"`.
6. Text that is equal under the comparison (`"A"` and `"a"` with an IgnoreCase
   comparison) stays equal: `Compare` returns 0.

Options (`NaturalSortOptions` flags):

| Flag | Effect |
|---|---|
| `IgnoreWhitespace` | White space separates segments but is otherwise ignored: `"file 10"` equals `"file10"`. It still splits text, so `"a b"` is two segments. |
| `AsciiDigitsOnly` | Only `0`-`9` are digits. By default every Unicode decimal digit (`char.IsDigit`, category Nd) is, so `"٢"` (Arabic-Indic 2) sorts as 2. |

The comparer is a total preorder for every comparison and option: reflexive,
antisymmetric and transitive. Property-based tests (CsCheck) check these laws
over random strings mixing digits, Unicode digits, case variants, zeros and
white space, as well as agreement with `BigInteger` for digit runs.

## Performance

Numbers from the CI `benchmark` job (BenchmarkDotNet 0.15.8 `--job short`, so
only 3 iterations: treat them as indicative), run
[52113961828](https://github.com/thanhan92f1/natsort-dotnet/actions/runs/52113961828).
Runner: GitHub-hosted `ubuntu-latest` (Ubuntu 26.04), Intel Xeon 6973P-C
3.60 GHz, 4 vCPU, .NET 8.0.34 x64 RyuJIT.

Sorting file-name-like strings (`IMG_123.jpg`, `Chapter 7 part 31`, `v3.12.5`, ...):

| Method | n = 1,000 | alloc | n = 10,000 | alloc |
|---|---:|---:|---:|---:|
| Regex "pad digits to 20" comparer, `Array.Sort` | 7,699 us | 13.6 MB | 104,401 us | 186 MB |
| Regex-padded keys + `OrderBy(key, Ordinal)` | 522 us | 686 KB | 6,792 us | 6.9 MB |
| `NaturalStringComparer.Ordinal`, `Array.Sort` | 470 us | 64 B | 7,409 us | 64 B |
| `OrderByNatural()` | 514 us | 28 KB | 7,990 us | 280 KB |

A single comparison of `"Chapter 12 - section 0007 - draft 3.docx"` with
`"... draft 10.docx"`:

| Method | Mean | Allocated |
|---|---:|---:|
| Regex pad + ordinal | 1,006.9 ns | 2,232 B |
| `NaturalSort.Compare` (ordinal) | 164.2 ns | 0 B |
| `NaturalSort.Compare` (invariant culture) | 197.0 ns | 0 B |

The per-comparison Regex comparer is the version usually copied from Stack
Overflow; it is 15-16x slower and allocates on every call. Precomputing padded
keys once is about as fast as NatSort, but it allocates a key per element,
silently mis-sorts numbers longer than the padding width, and only works for
ordinal comparison. The 64 B for `Array.Sort` is the comparer wrapper
allocated by the runtime, not by NatSort.


## Limitations

* Digits outside the Basic Multilingual Plane (surrogate pairs, e.g.
  mathematical digits U+1D7CE..) are treated as text.
* No decimal points, signs or thousands separators: `"1.5"` is the number 1,
  the text `"."` and the number 5; `"-3"` is text `"-"` then 3. This is what
  file managers do, not a numeric parser.
* Not identical to Windows Explorer / `StrCmpLogicalW` (which, for example,
  ignores case and handles some punctuation specially). Use
  `StringComparison.CurrentCultureIgnoreCase` for the closest behaviour.
* No `IEqualityComparer<string>`: a hash code consistent with culture-aware
  equality plus number normalisation is not provided.
* On netstandard2.0 (.NET Framework), culture-aware text comparison goes
  through `System.Memory`'s portable implementation and may allocate; ordinal
  comparisons do not. On net8.0 nothing allocates (checked by a test).
* Calling `comparer.Compare(null, null)` with literal nulls does not compile
  (ambiguous between the `string?` and `ReadOnlyMemory<char>` overloads);
  write `(string?)null`.

## Development

See [CONTRIBUTING.md](CONTRIBUTING.md). CI runs the tests on Linux, Windows and
macOS with .NET 8 and 9, the suite against the netstandard2.0 build,
`dotnet format --verify-no-changes`, `dotnet pack`, the benchmarks (ShortRun,
results in the job summary) and gitleaks.

## License

MIT, see [LICENSE](LICENSE).
