using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Xunit;

namespace NatSort.Tests;

public class NaturalSortTests
{
    private static void AssertOrder(NaturalStringComparer comparer, params string[] expected)
    {
        // Every pair, both directions, plus a sort of the reversed input.
        for (int i = 0; i < expected.Length; i++)
        {
            Assert.Equal(0, comparer.Compare(expected[i], expected[i]));
            for (int j = i + 1; j < expected.Length; j++)
            {
                Assert.True(
                    comparer.Compare(expected[i], expected[j]) < 0,
                    $"expected \"{expected[i]}\" < \"{expected[j]}\"");
                Assert.True(
                    comparer.Compare(expected[j], expected[i]) > 0,
                    $"expected \"{expected[j]}\" > \"{expected[i]}\"");
            }
        }

        string[] sorted = expected.Reverse().ToArray();
        Array.Sort(sorted, comparer);
        Assert.Equal(expected, sorted);
    }

    [Fact]
    public void NumbersCompareByValue()
    {
        AssertOrder(
            NaturalStringComparer.Ordinal,
            "file", "file1", "file2", "file9", "file10", "file11", "file100", "file1000");
    }

    [Fact]
    public void MixedSegments()
    {
        AssertOrder(
            NaturalStringComparer.Ordinal,
            "1", "2", "10", "a", "a1", "a2", "a10", "a10b", "a10c", "a11", "b");
    }

    [Fact]
    public void VersionLikeStrings()
    {
        AssertOrder(
            NaturalStringComparer.Ordinal,
            "v1.2.9", "v1.2.10", "v1.10.0", "v2.0", "v2.0.1", "v10.0");
    }

    [Fact]
    public void LeadingZerosBreakTiesOnly()
    {
        AssertOrder(NaturalStringComparer.Ordinal, "0", "00", "1", "01", "001", "2", "010", "11");

        // The tie-break applies only when everything else is equal.
        AssertOrder(NaturalStringComparer.Ordinal, "a01b", "a1c");
        AssertOrder(NaturalStringComparer.Ordinal, "a1b", "a01b");
        AssertOrder(NaturalStringComparer.Ordinal, "x1y02", "x01y2");
    }

    [Fact]
    public void ArbitrarilyLongNumbersDoNotOverflow()
    {
        string max = "n" + ulong.MaxValue.ToString(CultureInfo.InvariantCulture);
        string beyond = "n18446744073709551616";
        string huge = "n" + new string('9', 400);
        string huger = "n1" + new string('0', 400);

        AssertOrder(NaturalStringComparer.Ordinal, max, beyond, huge, huger);
        AssertOrder(NaturalStringComparer.Ordinal, "n" + new string('0', 500) + "7", "n8");
    }

    [Fact]
    public void UnicodeDigitsAreNumbersByDefault()
    {
        // U+0662 ARABIC-INDIC DIGIT TWO, U+0967 DEVANAGARI DIGIT ONE.
        AssertOrder(NaturalStringComparer.Ordinal, "file\u0662", "file10");
        AssertOrder(NaturalStringComparer.Ordinal, "page9", "page\u0967\u0660");

        // Same value, different script: equivalent except for the tie-break.
        var c = NaturalStringComparer.Ordinal;
        Assert.NotEqual(0, c.Compare("x2", "x\u0662"));
        Assert.Equal(-c.Compare("x2", "x\u0662"), c.Compare("x\u0662", "x2"));
    }

    [Fact]
    public void AsciiDigitsOnlyTreatsOtherDigitsAsText()
    {
        var c = new NaturalStringComparer(StringComparison.Ordinal, NaturalSortOptions.AsciiDigitsOnly);

        // "\u0662" is now text: "file\u0662" is a single text segment.
        AssertOrder(c, "file10", "file\u0662");
        AssertOrder(c, "file2", "file10");
    }

    [Fact]
    public void OrdinalIsCaseSensitive()
    {
        AssertOrder(NaturalStringComparer.Ordinal, "B1", "a1", "a2");
        Assert.NotEqual(0, NaturalStringComparer.Ordinal.Compare("A1", "a1"));
    }

    [Fact]
    public void IgnoreCaseComparisonsTreatCaseAsEqual()
    {
        AssertOrder(NaturalStringComparer.OrdinalIgnoreCase, "a1", "B1", "b2", "C10");
        Assert.Equal(0, NaturalStringComparer.OrdinalIgnoreCase.Compare("FILE10", "file10"));
        Assert.Equal(0, NaturalStringComparer.InvariantCultureIgnoreCase.Compare("FILE10", "file10"));

        // Numbers still tie-break on their spelling.
        Assert.True(NaturalStringComparer.OrdinalIgnoreCase.Compare("FILE1", "file01") < 0);
    }

    [Fact]
    public void CultureComparisonOrdersTextAlphabetically()
    {
        AssertOrder(NaturalStringComparer.InvariantCulture, "apple2", "apple10", "Banana1", "cherry");
        AssertOrder(NaturalStringComparer.Ordinal, "Banana1", "apple2", "apple10", "cherry");
    }

    [Fact]
    public void WhitespaceIsTextByDefault()
    {
        // "file" is a prefix of "file ", so it sorts first.
        AssertOrder(NaturalStringComparer.Ordinal, "file10", "file 2", "file 10");
    }

    [Fact]
    public void IgnoreWhitespaceOption()
    {
        var c = new NaturalStringComparer(StringComparison.Ordinal, NaturalSortOptions.IgnoreWhitespace);

        Assert.Equal(0, c.Compare("file 10", "file10"));
        Assert.Equal(0, c.Compare("  Chapter\t2 ", "Chapter2"));
        AssertOrder(c, "file 2", "file10", "file 11");

        // White space splits text into separate segments.
        AssertOrder(c, "a b", "ab");
    }

    [Fact]
    public void NullAndEmpty()
    {
        var c = NaturalStringComparer.Ordinal;
        Assert.Equal(0, c.Compare(null, null));
        Assert.True(c.Compare(null, string.Empty) < 0);
        Assert.True(c.Compare(string.Empty, null) > 0);
        AssertOrder(c, string.Empty, "0", "a");
    }

    [Fact]
    public void ResultIsAlwaysMinusOneZeroOrOne()
    {
        var c = NaturalStringComparer.Ordinal;
        Assert.Equal(-1, c.Compare("a", "z"));
        Assert.Equal(1, c.Compare("z1", "a"));
        Assert.Equal(-1, c.Compare("x1", "x99999"));
        Assert.Equal(0, c.Compare("same", "same"));
    }

    [Fact]
    public void AllEntryPointsAgree()
    {
        string[] samples = ["", "a", "a1", "a01", "a10", "A2", "b", "x\u0662", "z 9", "9z"];
        var comparers = new[]
        {
            NaturalStringComparer.Ordinal,
            NaturalStringComparer.OrdinalIgnoreCase,
            NaturalStringComparer.InvariantCulture,
            new NaturalStringComparer(StringComparison.CurrentCulture, NaturalSortOptions.IgnoreWhitespace),
        };

        foreach (NaturalStringComparer comparer in comparers)
        {
            IComparer<ReadOnlyMemory<char>> memory = comparer;
            foreach (string x in samples)
            {
                foreach (string y in samples)
                {
                    int expected = comparer.Compare(x, y);
                    Assert.Equal(expected, memory.Compare(x.AsMemory(), y.AsMemory()));
                    Assert.Equal(
                        expected,
                        NaturalSort.Compare(x.AsSpan(), y.AsSpan(), comparer.Comparison, comparer.Options));
                }
            }
        }
    }

    [Fact]
    public void SlicesOfLargerBuffersCompareLikeStrings()
    {
        ReadOnlyMemory<char> text = "prefix-file2-suffix|prefix-file10-suffix".AsMemory();
        ReadOnlyMemory<char> first = text.Slice(7, 5); // "file2"
        ReadOnlyMemory<char> second = text.Slice(27, 6); // "file10"

        Assert.Equal("file2", first.ToString());
        Assert.Equal("file10", second.ToString());
        Assert.Equal(-1, NaturalStringComparer.Ordinal.Compare(first, second));
    }

    [Fact]
    public void StaticCompareUsesOrdinalByDefault()
    {
        Assert.Equal(-1, NaturalSort.Compare("file2", "file10"));
        Assert.Equal(-1, NaturalSort.Compare("B", "a"));
    }

    [Fact]
    public void InvalidArgumentsThrow()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => new NaturalStringComparer((StringComparison)42));
        Assert.Throws<ArgumentOutOfRangeException>(
            () => new NaturalStringComparer(StringComparison.Ordinal, (NaturalSortOptions)8));
        Assert.Throws<ArgumentOutOfRangeException>(
            () => NaturalSort.Compare("a", "b", (StringComparison)(-1)));
    }

    [Fact]
    public void PropertiesReflectConstructorArguments()
    {
        var c = new NaturalStringComparer(StringComparison.InvariantCultureIgnoreCase, NaturalSortOptions.AsciiDigitsOnly);
        Assert.Equal(StringComparison.InvariantCultureIgnoreCase, c.Comparison);
        Assert.Equal(NaturalSortOptions.AsciiDigitsOnly, c.Options);
        Assert.Equal(StringComparison.Ordinal, NaturalStringComparer.Ordinal.Comparison);
        Assert.Equal(NaturalSortOptions.None, NaturalStringComparer.Ordinal.Options);
    }
}
