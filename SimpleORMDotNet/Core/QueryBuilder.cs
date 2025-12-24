using System;
using System.Collections.Generic;
using System.Linq.Expressions;
using System.Threading;
using System.Threading.Tasks;

namespace SimpleORMDotNet.Core;

/// <summary>
/// Fluent query builder for LINQ-style queries on a StaticSet.
/// </summary>
/// <typeparam name="TEntity">The entity type.</typeparam>
public sealed class QueryBuilder<TEntity> where TEntity : class
{
    private readonly StaticSet<TEntity> _set;
    private Expression<Func<TEntity, bool>>? _filter;
    private (Expression<Func<TEntity, object>>? keySelector, bool descending) _orderBy;
    private int? _take;
    private int? _skip;

    /// <summary>
    /// Initializes a new query builder for the given set.
    /// </summary>
    /// <param name="set">The underlying entity set.</param>
    public QueryBuilder(StaticSet<TEntity> set)
    {
        _set = set ?? throw new ArgumentNullException(nameof(set));
    }

    /// <summary>
    /// Adds a WHERE clause to the query.
    /// </summary>
    public QueryBuilder<TEntity> Where(Expression<Func<TEntity, bool>> predicate)
    {
        _filter = predicate;
        return this;
    }

    /// <summary>
    /// Adds an ORDER BY clause to the query.
    /// </summary>
    /// <param name="keySelector">Expression selecting the sort key.</param>
    /// <param name="descending">True for descending order, false for ascending.</param>
    public QueryBuilder<TEntity> OrderBy(Expression<Func<TEntity, object>> keySelector, bool descending = false)
    {
        _orderBy = (keySelector, descending);
        return this;
    }

    /// <summary>
    /// Adds a LIMIT clause to the query.
    /// </summary>
    public QueryBuilder<TEntity> Take(int count)
    {
        if (count < 0) throw new ArgumentOutOfRangeException(nameof(count), "Count must be non-negative.");
        _take = count;
        return this;
    }

    /// <summary>
    /// Adds an OFFSET clause to the query.
    /// </summary>
    public QueryBuilder<TEntity> Skip(int offset)
    {
        if (offset < 0) throw new ArgumentOutOfRangeException(nameof(offset), "Offset must be non-negative.");
        _skip = offset;
        return this;
    }

    /// <summary>
    /// Executes the query and returns the results as a list.
    /// </summary>
    public async Task<List<TEntity>> ToListAsync(CancellationToken ct = default)
    {
        // Build WHERE clause and parameters
        string whereClause = "";
        object?[] whereParameters = Array.Empty<object?>();
        if (_filter != null)
        {
            var translator = new QueryTranslator<TEntity>(_set.DatabaseType);
            (whereClause, whereParameters) = translator.Translate(_filter);
        }

        // Build ORDER BY clause
        string orderByClause = "";
        if (_orderBy.keySelector != null)
        {
            orderByClause = BuildOrderByClause(_orderBy.keySelector, _orderBy.descending);
        }

        // Build LIMIT/OFFSET clause
        string limitOffsetClause = BuildLimitOffsetClause(_take, _skip);

        // Construct final SQL
        string sql = $"SELECT * FROM {_set.TableName} {whereClause} {orderByClause} {limitOffsetClause}".Trim();

        return await _set.FromSqlRawAsync(sql, whereParameters, ct);
    }


    private static string BuildOrderByClause(Expression<Func<TEntity, object>> keySelector, bool descending)
    {
        // Simple extraction of property name; can be enhanced later.
        if (keySelector.Body is MemberExpression member)
        {
            string column = member.Member.Name;
            return $"ORDER BY {column} {(descending ? "DESC" : "ASC")}";
        }
        if (keySelector.Body is UnaryExpression unary && unary.NodeType == ExpressionType.Convert && unary.Operand is MemberExpression convertedMember)
        {
            string column = convertedMember.Member.Name;
            return $"ORDER BY {column} {(descending ? "DESC" : "ASC")}";
        }
        throw new NotSupportedException("Complex order‑by expressions are not yet supported.");
    }

    private static string BuildLimitOffsetClause(int? take, int? skip)
    {
        if (take.HasValue && skip.HasValue)
            return $"LIMIT {take.Value} OFFSET {skip.Value}";
        if (take.HasValue)
            return $"LIMIT {take.Value}";
        if (skip.HasValue)
            return $"OFFSET {skip.Value}";
        return "";
    }
}