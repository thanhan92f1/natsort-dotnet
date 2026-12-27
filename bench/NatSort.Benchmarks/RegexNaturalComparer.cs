using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace NatSort.Benchmarks;

/// <summary>
/// The common Stack Overflow approach: left-pad every digit run with zeros
/// and compare the padded strings ordinally. Allocates on every call and
/// breaks for numbers longer than the padding width.
/// </summary>
public sealed partial class RegexNaturalComparer : IComparer<string>
{
    public static RegexNaturalComparer Instance { get; } = new();

    public static string PadNumbers(string s)
    {
        return Digits().Replace(s, static m => m.Value.PadLeft(20, '0'));
    }

    public int Compare(string? x, string? y)
    {
        return string.CompareOrdinal(x is null ? null : PadNumbers(x), y is null ? null : PadNumbers(y));
    }

    [GeneratedRegex(@"\d+", RegexOptions.CultureInvariant)]
    private static partial Regex Digits();
}
