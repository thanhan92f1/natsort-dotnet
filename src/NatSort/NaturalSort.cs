using System;
using System.Globalization;

namespace NatSort;

/// <summary>
/// Allocation-free natural ("human") string comparison: runs of digits are
/// compared by numeric value, so <c>"file2"</c> sorts before <c>"file10"</c>.
/// </summary>
/// <remarks>
/// <para>
/// A string is split into segments: maximal runs of decimal digits (numbers)
/// and maximal runs of anything else (text). Segments are compared pairwise
/// from the start; the first difference decides. A string that runs out of
/// segments first sorts first, and a number sorts before text.
/// </para>
/// <para>
/// Numbers are compared by value without parsing them into an integer type,
/// so digit runs of any length work: leading zeros are skipped, a shorter
/// remaining run is smaller, equal lengths compare digit by digit. Text is
/// compared with the chosen <see cref="StringComparison"/>.
/// </para>
/// <para>
/// When everything above is equal, the first number that was written
/// differently decides: fewer leading zeros first (<c>"1" &lt; "01" &lt; "001"</c>),
/// then the digit characters themselves (for mixed scripts). Text that is equal
/// under the chosen comparison (for example <c>"A"</c> and <c>"a"</c> with an
/// IgnoreCase comparison) stays equal, and the result is 0.
/// </para>
/// <para>
/// The result is a total preorder for every comparison and option, so it is
/// safe for sorting: it is reflexive, antisymmetric and transitive.
/// </para>
/// </remarks>
public static class NaturalSort
{
    private const NaturalSortOptions AllOptions =
        NaturalSortOptions.IgnoreWhitespace | NaturalSortOptions.AsciiDigitsOnly;

    /// <summary>
    /// Compares two character spans in natural order.
    /// </summary>
    /// <param name="x">The first span.</param>
    /// <param name="y">The second span.</param>
    /// <param name="comparison">How text segments are compared.</param>
    /// <param name="options">Segmentation options.</param>
    /// <returns>
    /// A negative number if <paramref name="x"/> sorts first, a positive number
    /// if <paramref name="y"/> sorts first, 0 if they are equivalent. The value
    /// is always -1, 0 or 1.
    /// </returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="comparison"/> or <paramref name="options"/> is not a
    /// defined value.
    /// </exception>
    public static int Compare(
        ReadOnlySpan<char> x,
        ReadOnlySpan<char> y,
        StringComparison comparison = StringComparison.Ordinal,
        NaturalSortOptions options = NaturalSortOptions.None)
    {
        Validate(comparison, options);
        return CompareCore(x, y, comparison, options);
    }

    internal static void Validate(StringComparison comparison, NaturalSortOptions options)
    {
        switch (comparison)
        {
            case StringComparison.CurrentCulture:
            case StringComparison.CurrentCultureIgnoreCase:
            case StringComparison.InvariantCulture:
            case StringComparison.InvariantCultureIgnoreCase:
            case StringComparison.Ordinal:
            case StringComparison.OrdinalIgnoreCase:
                break;
            default:
                throw new ArgumentOutOfRangeException(
                    nameof(comparison), comparison, "Not a defined StringComparison value.");
        }

        NaturalSortOptions unknown = options & ~AllOptions;
        if (unknown != NaturalSortOptions.None)
        {
            throw new ArgumentOutOfRangeException(
                nameof(options), options, "Contains undefined NaturalSortOptions flags.");
        }
    }

    internal static int CompareCore(
        ReadOnlySpan<char> x,
        ReadOnlySpan<char> y,
        StringComparison comparison,
        NaturalSortOptions options)
    {
        bool asciiOnly = (options & NaturalSortOptions.AsciiDigitsOnly) != 0;
        bool skipWhitespace = (options & NaturalSortOptions.IgnoreWhitespace) != 0;
        int ix = 0;
        int iy = 0;
        int tieBreak = 0;

        while (true)
        {
            if (skipWhitespace)
            {
                ix = SkipWhitespace(x, ix);
                iy = SkipWhitespace(y, iy);
            }

            bool endX = ix >= x.Length;
            bool endY = iy >= y.Length;
            if (endX || endY)
            {
                if (endX && endY)
                {
                    return tieBreak;
                }

                return endX ? -1 : 1;
            }

            int startX = ix;
            int startY = iy;
            bool digitX = IsDigit(x[ix], asciiOnly);
            bool digitY = IsDigit(y[iy], asciiOnly);

            if (digitX != digitY)
            {
                return digitX ? -1 : 1;
            }

            int result;
            if (digitX)
            {
                ix = ScanDigits(x, ix, asciiOnly);
                iy = ScanDigits(y, iy, asciiOnly);
                result = CompareNumbers(
                    x.Slice(startX, ix - startX),
                    y.Slice(startY, iy - startY),
                    ref tieBreak);
            }
            else
            {
                ix = ScanText(x, ix, asciiOnly, skipWhitespace);
                iy = ScanText(y, iy, asciiOnly, skipWhitespace);
                result = CompareText(
                    x.Slice(startX, ix - startX),
                    y.Slice(startY, iy - startY),
                    comparison);
            }

            if (result != 0)
            {
                return result;
            }
        }
    }

    private static bool IsDigit(char c, bool asciiOnly)
    {
        if (c <= '9')
        {
            return c >= '0';
        }

        return !asciiOnly && c > '\u007f' && char.IsDigit(c);
    }

    private static int DigitValue(char c)
    {
        return c <= '9' ? c - '0' : CharUnicodeInfo.GetDecimalDigitValue(c);
    }

    private static int SkipWhitespace(ReadOnlySpan<char> s, int i)
    {
        while (i < s.Length && char.IsWhiteSpace(s[i]))
        {
            i++;
        }

        return i;
    }

    private static int ScanDigits(ReadOnlySpan<char> s, int i, bool asciiOnly)
    {
        while (i < s.Length && IsDigit(s[i], asciiOnly))
        {
            i++;
        }

        return i;
    }

    private static int ScanText(ReadOnlySpan<char> s, int i, bool asciiOnly, bool stopAtWhitespace)
    {
        while (i < s.Length)
        {
            char c = s[i];
            if (IsDigit(c, asciiOnly) || (stopAtWhitespace && char.IsWhiteSpace(c)))
            {
                break;
            }

            i++;
        }

        return i;
    }

    private static int CountLeadingZeros(ReadOnlySpan<char> digits)
    {
        int n = 0;
        while (n < digits.Length && DigitValue(digits[n]) == 0)
        {
            n++;
        }

        return n;
    }

    private static int CompareNumbers(ReadOnlySpan<char> a, ReadOnlySpan<char> b, ref int tieBreak)
    {
        int zerosA = CountLeadingZeros(a);
        int zerosB = CountLeadingZeros(b);
        ReadOnlySpan<char> sigA = a.Slice(zerosA);
        ReadOnlySpan<char> sigB = b.Slice(zerosB);

        // More significant digits means a larger number.
        if (sigA.Length != sigB.Length)
        {
            return sigA.Length < sigB.Length ? -1 : 1;
        }

        for (int i = 0; i < sigA.Length; i++)
        {
            int da = DigitValue(sigA[i]);
            int db = DigitValue(sigB[i]);
            if (da != db)
            {
                return da < db ? -1 : 1;
            }
        }

        // Same value. Remember the first difference in spelling, used only if
        // the rest of the strings are equivalent.
        if (tieBreak == 0)
        {
            if (zerosA != zerosB)
            {
                tieBreak = zerosA < zerosB ? -1 : 1;
            }
            else
            {
                tieBreak = Math.Sign(a.SequenceCompareTo(b));
            }
        }

        return 0;
    }

    private static int CompareText(ReadOnlySpan<char> a, ReadOnlySpan<char> b, StringComparison comparison)
    {
        int c = comparison == StringComparison.Ordinal
            ? a.SequenceCompareTo(b)
            : a.CompareTo(b, comparison);
        return Math.Sign(c);
    }
}
