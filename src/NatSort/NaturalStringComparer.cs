using System;
using System.Collections.Generic;

namespace NatSort;

/// <summary>
/// An <see cref="IComparer{T}"/> that orders strings naturally: <c>"file2"</c>
/// before <c>"file10"</c>. Comparisons do not allocate. See
/// <see cref="NaturalSort"/> for the exact rules.
/// </summary>
/// <remarks>
/// Instances are immutable and thread-safe. <see langword="null"/> sorts
/// before every other string.
/// </remarks>
public sealed class NaturalStringComparer : IComparer<string?>, IComparer<ReadOnlyMemory<char>>
{
    /// <summary>
    /// Initializes a comparer.
    /// </summary>
    /// <param name="comparison">How text segments are compared.</param>
    /// <param name="options">Segmentation options.</param>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="comparison"/> or <paramref name="options"/> is not a
    /// defined value.
    /// </exception>
    public NaturalStringComparer(
        StringComparison comparison = StringComparison.Ordinal,
        NaturalSortOptions options = NaturalSortOptions.None)
    {
        NaturalSort.Validate(comparison, options);
        Comparison = comparison;
        Options = options;
    }

    /// <summary>Gets a comparer that compares text ordinally (case-sensitive).</summary>
    public static NaturalStringComparer Ordinal { get; } = new(StringComparison.Ordinal);

    /// <summary>Gets a comparer that compares text ordinally, ignoring case.</summary>
    public static NaturalStringComparer OrdinalIgnoreCase { get; } = new(StringComparison.OrdinalIgnoreCase);

    /// <summary>Gets a comparer that uses the current culture at comparison time.</summary>
    public static NaturalStringComparer CurrentCulture { get; } = new(StringComparison.CurrentCulture);

    /// <summary>Gets a comparer that uses the current culture, ignoring case.</summary>
    public static NaturalStringComparer CurrentCultureIgnoreCase { get; } = new(StringComparison.CurrentCultureIgnoreCase);

    /// <summary>Gets a comparer that uses the invariant culture.</summary>
    public static NaturalStringComparer InvariantCulture { get; } = new(StringComparison.InvariantCulture);

    /// <summary>Gets a comparer that uses the invariant culture, ignoring case.</summary>
    public static NaturalStringComparer InvariantCultureIgnoreCase { get; } = new(StringComparison.InvariantCultureIgnoreCase);

    /// <summary>Gets how text segments are compared.</summary>
    public StringComparison Comparison { get; }

    /// <summary>Gets the segmentation options.</summary>
    public NaturalSortOptions Options { get; }

    /// <summary>Compares two strings in natural order.</summary>
    /// <param name="x">The first string, or <see langword="null"/>.</param>
    /// <param name="y">The second string, or <see langword="null"/>.</param>
    /// <returns>-1, 0 or 1.</returns>
    public int Compare(string? x, string? y)
    {
        if (ReferenceEquals(x, y))
        {
            return 0;
        }

        if (x is null)
        {
            return -1;
        }

        if (y is null)
        {
            return 1;
        }

        return NaturalSort.CompareCore(x.AsSpan(), y.AsSpan(), Comparison, Options);
    }

    /// <summary>Compares two character buffers in natural order.</summary>
    /// <param name="x">The first buffer.</param>
    /// <param name="y">The second buffer.</param>
    /// <returns>-1, 0 or 1.</returns>
    public int Compare(ReadOnlyMemory<char> x, ReadOnlyMemory<char> y)
    {
        return NaturalSort.CompareCore(x.Span, y.Span, Comparison, Options);
    }
}
