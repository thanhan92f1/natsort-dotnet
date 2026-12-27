using System;
using System.Collections.Generic;
using System.Linq;

namespace NatSort;

/// <summary>
/// LINQ helpers that sort sequences in natural order. Like
/// <c>Enumerable.OrderBy</c> they are lazy and stable.
/// </summary>
public static class NaturalSortExtensions
{
    /// <summary>Sorts strings in ascending natural order.</summary>
    /// <param name="source">The strings to sort.</param>
    /// <param name="comparison">How text segments are compared.</param>
    /// <param name="options">Segmentation options.</param>
    /// <returns>An ordered sequence.</returns>
    public static IOrderedEnumerable<string> OrderByNatural(
        this IEnumerable<string> source,
        StringComparison comparison = StringComparison.Ordinal,
        NaturalSortOptions options = NaturalSortOptions.None)
    {
        return source.OrderBy(static s => s, new NaturalStringComparer(comparison, options));
    }

    /// <summary>Sorts strings in descending natural order.</summary>
    /// <param name="source">The strings to sort.</param>
    /// <param name="comparison">How text segments are compared.</param>
    /// <param name="options">Segmentation options.</param>
    /// <returns>An ordered sequence.</returns>
    public static IOrderedEnumerable<string> OrderByNaturalDescending(
        this IEnumerable<string> source,
        StringComparison comparison = StringComparison.Ordinal,
        NaturalSortOptions options = NaturalSortOptions.None)
    {
        return source.OrderByDescending(static s => s, new NaturalStringComparer(comparison, options));
    }

    /// <summary>Sorts elements by a string key in ascending natural order.</summary>
    /// <typeparam name="TSource">The element type.</typeparam>
    /// <param name="source">The elements to sort.</param>
    /// <param name="keySelector">Extracts the sort key.</param>
    /// <param name="comparison">How text segments are compared.</param>
    /// <param name="options">Segmentation options.</param>
    /// <returns>An ordered sequence.</returns>
    public static IOrderedEnumerable<TSource> OrderByNatural<TSource>(
        this IEnumerable<TSource> source,
        Func<TSource, string?> keySelector,
        StringComparison comparison = StringComparison.Ordinal,
        NaturalSortOptions options = NaturalSortOptions.None)
    {
        return source.OrderBy(keySelector, new NaturalStringComparer(comparison, options));
    }

    /// <summary>Sorts elements by a string key in descending natural order.</summary>
    /// <typeparam name="TSource">The element type.</typeparam>
    /// <param name="source">The elements to sort.</param>
    /// <param name="keySelector">Extracts the sort key.</param>
    /// <param name="comparison">How text segments are compared.</param>
    /// <param name="options">Segmentation options.</param>
    /// <returns>An ordered sequence.</returns>
    public static IOrderedEnumerable<TSource> OrderByNaturalDescending<TSource>(
        this IEnumerable<TSource> source,
        Func<TSource, string?> keySelector,
        StringComparison comparison = StringComparison.Ordinal,
        NaturalSortOptions options = NaturalSortOptions.None)
    {
        return source.OrderByDescending(keySelector, new NaturalStringComparer(comparison, options));
    }

    /// <summary>Performs a subsequent ascending natural ordering by a string key.</summary>
    /// <typeparam name="TSource">The element type.</typeparam>
    /// <param name="source">An already ordered sequence.</param>
    /// <param name="keySelector">Extracts the sort key.</param>
    /// <param name="comparison">How text segments are compared.</param>
    /// <param name="options">Segmentation options.</param>
    /// <returns>An ordered sequence.</returns>
    public static IOrderedEnumerable<TSource> ThenByNatural<TSource>(
        this IOrderedEnumerable<TSource> source,
        Func<TSource, string?> keySelector,
        StringComparison comparison = StringComparison.Ordinal,
        NaturalSortOptions options = NaturalSortOptions.None)
    {
        return source.ThenBy(keySelector, new NaturalStringComparer(comparison, options));
    }

    /// <summary>Performs a subsequent descending natural ordering by a string key.</summary>
    /// <typeparam name="TSource">The element type.</typeparam>
    /// <param name="source">An already ordered sequence.</param>
    /// <param name="keySelector">Extracts the sort key.</param>
    /// <param name="comparison">How text segments are compared.</param>
    /// <param name="options">Segmentation options.</param>
    /// <returns>An ordered sequence.</returns>
    public static IOrderedEnumerable<TSource> ThenByNaturalDescending<TSource>(
        this IOrderedEnumerable<TSource> source,
        Func<TSource, string?> keySelector,
        StringComparison comparison = StringComparison.Ordinal,
        NaturalSortOptions options = NaturalSortOptions.None)
    {
        return source.ThenByDescending(keySelector, new NaturalStringComparer(comparison, options));
    }
}
