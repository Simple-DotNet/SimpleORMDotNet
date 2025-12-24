using System;
using System.Linq.Expressions;
using System.Threading;
using System.Threading.Tasks;
using SimpleORMDotNet.Core;

namespace SimpleORMDotNet;

/// <summary>
/// Extension methods for LINQ-style queries on StaticSet.
/// </summary>
public static class QueryableExtensions
{
    /// <summary>
    /// Starts a fluent query on the given entity set.
    /// </summary>
    public static QueryBuilder<T> AsQueryable<T>(this StaticSet<T> set) where T : class
        => new QueryBuilder<T>(set);

    /// <summary>
    /// Filters the set based on a predicate.
    /// </summary>
    public static QueryBuilder<T> Where<T>(this StaticSet<T> set, Expression<Func<T, bool>> predicate) where T : class
        => set.AsQueryable().Where(predicate);

    /// <summary>
    /// Sorts the set by the specified key in ascending order.
    /// </summary>
    public static QueryBuilder<T> OrderBy<T>(this StaticSet<T> set, Expression<Func<T, object>> keySelector) where T : class
        => set.AsQueryable().OrderBy(keySelector, descending: false);

    /// <summary>
    /// Sorts the set by the specified key in descending order.
    /// </summary>
    public static QueryBuilder<T> OrderByDescending<T>(this StaticSet<T> set, Expression<Func<T, object>> keySelector) where T : class
        => set.AsQueryable().OrderBy(keySelector, descending: true);

    /// <summary>
    /// Limits the number of results returned.
    /// </summary>
    public static QueryBuilder<T> Take<T>(this StaticSet<T> set, int count) where T : class
        => set.AsQueryable().Take(count);

    /// <summary>
    /// Skips a specified number of results.
    /// </summary>
    public static QueryBuilder<T> Skip<T>(this StaticSet<T> set, int offset) where T : class
        => set.AsQueryable().Skip(offset);

    /// <summary>
    /// Executes the query and returns the results as a list.
    /// </summary>
    public static Task<List<T>> ToListAsync<T>(this QueryBuilder<T> builder, CancellationToken ct = default) where T : class
        => builder.ToListAsync(ct);
}