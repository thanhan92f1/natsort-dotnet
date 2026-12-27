using System;

namespace NatSort;

/// <summary>
/// Options that change how strings are split into number and text segments.
/// </summary>
[Flags]
public enum NaturalSortOptions
{
    /// <summary>Default behaviour.</summary>
    None = 0,

    /// <summary>
    /// White-space characters separate segments but are otherwise ignored, so
    /// <c>"file 10"</c> and <c>"file10"</c> compare as equal. White space
    /// inside a text segment still splits it: <c>"a b"</c> is the two
    /// segments <c>"a"</c> and <c>"b"</c>, not <c>"ab"</c>.
    /// </summary>
    IgnoreWhitespace = 1,

    /// <summary>
    /// Only the ASCII digits <c>'0'</c>-<c>'9'</c> form numbers. By default every
    /// Unicode decimal digit (<see cref="char.IsDigit(char)"/>, category Nd)
    /// does, so <c>"٢"</c> (Arabic-Indic two) sorts as the number 2.
    /// </summary>
    AsciiDigitsOnly = 2,
}
