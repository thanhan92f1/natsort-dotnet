using System;
using System.Globalization;
using System.Linq;
using BenchmarkDotNet.Attributes;

namespace NatSort.Benchmarks;

[MemoryDiagnoser]
public class SortBenchmarks
{
    private string[] _data = [];
    private string[] _work = [];

    [Params(1_000, 10_000)]
    public int Count { get; set; }

    [GlobalSetup]
    public void Setup()
    {
        // Deterministic file-name-like data without System.Random.
        string[] templates = ["IMG_{0}.jpg", "file{0}.txt", "Chapter {0} part {1}", "v{1}.{0}.{2}", "report-{2}-{0}"];
        uint state = 12345;
        _data = new string[Count];
        for (int i = 0; i < Count; i++)
        {
            state = (state * 1_103_515_245u) + 12_345u;
            uint a = (state >> 8) % 5000u;
            uint b = (state >> 4) % 40u;
            uint c = state % 13u;
            _data[i] = string.Format(CultureInfo.InvariantCulture, templates[i % templates.Length], a, b, c);
        }

        _work = new string[Count];
    }

    [Benchmark(Baseline = true, Description = "Regex pad + ordinal (IComparer)")]
    public string RegexComparer()
    {
        Array.Copy(_data, _work, _data.Length);
        Array.Sort(_work, RegexNaturalComparer.Instance);
        return _work[0];
    }

    [Benchmark(Description = "Regex pad keys + OrderBy")]
    public string RegexKeysOrderBy()
    {
        // ToArray forces a full sort (First() alone would be a linear scan).
        return _data.OrderBy(RegexNaturalComparer.PadNumbers, StringComparer.Ordinal).ToArray()[0];
    }

    [Benchmark(Description = "NaturalStringComparer (Array.Sort)")]
    public string NaturalComparer()
    {
        Array.Copy(_data, _work, _data.Length);
        Array.Sort(_work, NaturalStringComparer.Ordinal);
        return _work[0];
    }

    [Benchmark(Description = "OrderByNatural (LINQ)")]
    public string OrderByNatural()
    {
        return _data.OrderByNatural().ToArray()[0];
    }
}

[MemoryDiagnoser]
public class CompareBenchmarks
{
    private const string Left = "Chapter 12 - section 0007 - draft 3.docx";
    private const string Right = "Chapter 12 - section 0007 - draft 10.docx";

    [Benchmark(Baseline = true, Description = "Regex pad + ordinal")]
    public int Regex()
    {
        return RegexNaturalComparer.Instance.Compare(Left, Right);
    }

    [Benchmark(Description = "NaturalSort.Compare (ordinal)")]
    public int NaturalOrdinal()
    {
        return NaturalSort.Compare(Left, Right);
    }

    [Benchmark(Description = "NaturalSort.Compare (invariant culture)")]
    public int NaturalInvariant()
    {
        return NaturalSort.Compare(Left, Right, StringComparison.InvariantCulture);
    }
}
