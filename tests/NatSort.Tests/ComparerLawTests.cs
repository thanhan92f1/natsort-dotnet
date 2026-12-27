using System;
using System.Globalization;
using System.Linq;
using System.Numerics;
using CsCheck;
using Xunit;

namespace NatSort.Tests;

/// <summary>
/// Property-based checks of the comparer laws over random strings drawn from
/// a small alphabet, so that digits, case variants, zeros and white space
/// collide often.
/// </summary>
public class ComparerLawTests
{
    private const string Alphabet = "aAbB 0012389\u0660\u0662._-";
    private const long Iterations = 20_000;

    private static readonly Gen<string> GenText =
        Gen.String[Gen.Int[0, Alphabet.Length - 1].Select(i => Alphabet[i]), 0, 10];

    private static readonly NaturalStringComparer[] Comparers =
    [
        NaturalStringComparer.Ordinal,
        NaturalStringComparer.OrdinalIgnoreCase,
        NaturalStringComparer.InvariantCulture,
        NaturalStringComparer.InvariantCultureIgnoreCase,
        new NaturalStringComparer(StringComparison.Ordinal, NaturalSortOptions.IgnoreWhitespace),
        new NaturalStringComparer(StringComparison.OrdinalIgnoreCase, NaturalSortOptions.AsciiDigitsOnly),
        new NaturalStringComparer(
            StringComparison.InvariantCulture,
            NaturalSortOptions.IgnoreWhitespace | NaturalSortOptions.AsciiDigitsOnly),
    ];

    private static readonly Gen<NaturalStringComparer> GenComparer =
        Gen.Int[0, Comparers.Length - 1].Select(i => Comparers[i]);

    [Fact]
    public void Reflexive()
    {
        Gen.Select(GenComparer, GenText).Sample(
            t => t.Item1.Compare(t.Item2, new string(t.Item2.ToCharArray())) == 0,
            iter: Iterations);
    }

    [Fact]
    public void Antisymmetric()
    {
        Gen.Select(GenComparer, GenText, GenText).Sample(
            t => t.Item1.Compare(t.Item2, t.Item3) == -t.Item1.Compare(t.Item3, t.Item2),
            iter: Iterations);
    }

    [Fact]
    public void Transitive()
    {
        Gen.Select(GenComparer, GenText, GenText, GenText).Sample(
            t =>
            {
                NaturalStringComparer c = t.Item1;
                string[] s = [t.Item2, t.Item3, t.Item4];
                Array.Sort(s, c);

                // After sorting, s[0] <= s[1] <= s[2] must imply s[0] <= s[2],
                // and equality must be transitive too.
                bool ordered = c.Compare(s[0], s[1]) <= 0 && c.Compare(s[1], s[2]) <= 0;
                bool chain = c.Compare(s[0], s[2]) <= 0;
                bool equalities = !(c.Compare(s[0], s[1]) == 0 && c.Compare(s[1], s[2]) == 0)
                    || c.Compare(s[0], s[2]) == 0;
                return ordered && chain && equalities;
            },
            iter: Iterations);
    }

    [Fact]
    public void SortedListIsPairwiseOrdered()
    {
        Gen.Select(GenComparer, GenText.Array[2, 30]).Sample(
            t =>
            {
                NaturalStringComparer c = t.Item1;
                string[] items = t.Item2;
                Array.Sort(items, c);
                for (int i = 0; i < items.Length; i++)
                {
                    for (int j = i + 1; j < items.Length; j++)
                    {
                        if (c.Compare(items[i], items[j]) > 0)
                        {
                            return false;
                        }
                    }
                }

                return true;
            },
            iter: 2_000);
    }

    [Fact]
    public void OrdinalZeroMeansIdentical()
    {
        Gen.Select(GenText, GenText).Sample(
            t => (NaturalStringComparer.Ordinal.Compare(t.Item1, t.Item2) == 0)
                == string.Equals(t.Item1, t.Item2, StringComparison.Ordinal),
            iter: Iterations);
    }

    [Fact]
    public void OrdinalIgnoreCaseZeroMeansEqualIgnoringCase()
    {
        Gen.Select(GenText, GenText).Sample(
            t => (NaturalStringComparer.OrdinalIgnoreCase.Compare(t.Item1, t.Item2) == 0)
                == string.Equals(t.Item1, t.Item2, StringComparison.OrdinalIgnoreCase),
            iter: Iterations);
    }

    [Fact]
    public void DigitRunsCompareLikeBigIntegers()
    {
        Gen<string> genDigits = Gen.String[Gen.Int[0, 9].Select(i => (char)('0' + i)), 1, 40];
        Gen.Select(genDigits, genDigits).Sample(
            t =>
            {
                BigInteger a = BigInteger.Parse(t.Item1, NumberStyles.None, CultureInfo.InvariantCulture);
                BigInteger b = BigInteger.Parse(t.Item2, NumberStyles.None, CultureInfo.InvariantCulture);
                int natural = NaturalStringComparer.Ordinal.Compare("item" + t.Item1 + "x", "item" + t.Item2 + "x");
                if (a == b)
                {
                    return Math.Sign(natural) == Math.Sign(LeadingZeroTieBreak(t.Item1, t.Item2));
                }

                return Math.Sign(natural) == a.CompareTo(b);
            },
            iter: Iterations);
    }

    [Fact]
    public void ResultsAreNormalized()
    {
        Gen.Select(GenComparer, GenText, GenText).Sample(
            t => t.Item1.Compare(t.Item2, t.Item3) is -1 or 0 or 1,
            iter: Iterations);
    }

    private static int LeadingZeroTieBreak(string a, string b)
    {
        int za = a.TakeWhile(ch => ch == '0').Count();
        int zb = b.TakeWhile(ch => ch == '0').Count();
        return za != zb ? za.CompareTo(zb) : string.CompareOrdinal(a, b);
    }
}
