using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.Versioning;
using Xunit;

namespace NatSort.Tests;

public class LinqAndAllocationTests
{
    private sealed record Item(string Folder, string? Name);

    private static bool LibraryIsNetStandard =>
        typeof(NaturalSort).Assembly
            .GetCustomAttribute<TargetFrameworkAttribute>()?
            .FrameworkName.StartsWith(".NETStandard", StringComparison.Ordinal) == true;

    [Fact]
    public void OrderByNaturalSortsStrings()
    {
        var files = new List<string> { "img12.png", "img10.png", "IMG2.png", "img1.png" };

        Assert.Equal(
            new[] { "IMG2.png", "img1.png", "img10.png", "img12.png" },
            files.OrderByNatural());
        Assert.Equal(
            new[] { "img1.png", "IMG2.png", "img10.png", "img12.png" },
            files.OrderByNatural(StringComparison.OrdinalIgnoreCase));
        Assert.Equal(
            new[] { "img12.png", "img10.png", "IMG2.png", "img1.png" },
            files.OrderByNaturalDescending(StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void OrderByNaturalWithKeySelectorAndThenBy()
    {
        var items = new[]
        {
            new Item("disk10", "part2"),
            new Item("disk2", "part10"),
            new Item("disk2", "part9"),
            new Item("disk10", null),
            new Item("disk2", "part 1"),
        };

        Item[] sorted = items
            .OrderByNatural(i => i.Folder)
            .ThenByNatural(i => i.Name, StringComparison.Ordinal, NaturalSortOptions.IgnoreWhitespace)
            .ToArray();

        Assert.Equal(
            new[] { "disk2/part 1", "disk2/part9", "disk2/part10", "disk10/", "disk10/part2" },
            sorted.Select(i => i.Folder + "/" + i.Name));

        // Without IgnoreWhitespace "part 1" has the text segment "part ", which
        // sorts after "part", so it is the largest name in disk2.
        Item[] reversed = items
            .OrderByNaturalDescending(i => i.Folder)
            .ThenByNaturalDescending(i => i.Name)
            .ToArray();

        Assert.Equal(
            new[] { "disk10/part2", "disk10/", "disk2/part 1", "disk2/part10", "disk2/part9" },
            reversed.Select(i => i.Folder + "/" + i.Name));
    }

    [Fact]
    public void OrderByNaturalIsStable()
    {
        var items = new[] { new Item("a", "x1"), new Item("b", "X1"), new Item("c", "x01") };

        // "x1" and "X1" are equal ignoring case, so their input order is kept.
        Assert.Equal(
            new[] { "a", "b", "c" },
            items.OrderByNatural(i => i.Name, StringComparison.OrdinalIgnoreCase).Select(i => i.Folder));
    }

    [Fact]
    public void LinqHelpersValidateArguments()
    {
        string[] source = ["a"];
        Assert.Throws<ArgumentOutOfRangeException>(
            () => source.OrderByNatural((StringComparison)99));
        Assert.Throws<ArgumentNullException>(
            () => ((IEnumerable<string>)null!).OrderByNatural());
    }

    [Theory]
    [InlineData(StringComparison.Ordinal)]
    [InlineData(StringComparison.OrdinalIgnoreCase)]
    [InlineData(StringComparison.InvariantCulture)]
    [InlineData(StringComparison.InvariantCultureIgnoreCase)]
    public void ComparisonsDoNotAllocate(StringComparison comparison)
    {
        // The netstandard2.0 build relies on System.Memory, whose culture-aware
        // span comparison copies to strings; only ordinal is allocation-free there.
        if (LibraryIsNetStandard && comparison is not (StringComparison.Ordinal or StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        var comparer = new NaturalStringComparer(comparison, NaturalSortOptions.IgnoreWhitespace);
        string[] data =
        [
            "file1.txt", "file10.txt", "File2.txt", "file 3.txt", "file0003.txt",
            "chapter 12 part 7", "chapter 12 part 10", "v1.2.10", "v1.10.2",
            "x" + new string('9', 64), "x" + new string('9', 63) + "8", "\u0662\u0660 items",
        ];

        int sink = 0;
        for (int i = 0; i < data.Length; i++)
        {
            sink += comparer.Compare(data[i], data[(i + 1) % data.Length]); // warm up
        }

        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int round = 0; round < 200; round++)
        {
            foreach (string x in data)
            {
                foreach (string y in data)
                {
                    sink += comparer.Compare(x, y);
                }
            }
        }

        long allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.Equal(0L, allocated);
        Assert.InRange(sink, int.MinValue, int.MaxValue);
    }
}
