# NatSort

[![CI](https://github.com/thanhan92f1/natsort-dotnet/actions/workflows/ci.yml/badge.svg)](https://github.com/thanhan92f1/natsort-dotnet/actions/workflows/ci.yml)

Cross-platform, allocation-free **natural sort order** for .NET:
`file2` sorts before `file10`.

```csharp
using NatSort;

var files = new[] { "file10.txt", "file2.txt", "File1.txt" };

files.OrderByNatural();                                   // File1, file2, file10 (ordinal)
Array.Sort(files, NaturalStringComparer.OrdinalIgnoreCase);
int c = NaturalSort.Compare("v1.2.10", "v1.10.0");       // -1, span-based, no allocation
```

> Status: early development; see the CHANGELOG for what is implemented.

## Why

"Natural sort order in C#" is one of the most viewed .NET questions on Stack
Overflow ([question 248603](https://stackoverflow.com/questions/248603)). The
popular answers either P/Invoke `StrCmpLogicalW` from `shlwapi.dll`, which only
exists on Windows and has its own quirks, or build a comparer around `Regex`
that allocates on every comparison and often overflows or mis-sorts long
digit runs (see also
[question 3717132](https://stackoverflow.com/questions/3717132)). .NET 10 adds
`CompareOptions.NumericOrdering`, but only for culture-aware comparisons and
only on .NET 10 or later.

## License

MIT, see [LICENSE](LICENSE).
