using System;
using System.Collections.Generic;
using System.Linq.Expressions;
using System.Text;
using System.Runtime.CompilerServices;
using SimpleORMDotNet_Generator;
using System.Reflection;
using SimpleORMDotNet.Attributes;

namespace SimpleORMDotNet.Core;

/// <summary>
/// Translates a LINQ expression tree into a SQL WHERE clause and parameter list.
/// This class must be public because source-generated code needs to access it from consuming assemblies.
/// </summary>
[System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
public sealed class QueryTranslator<T> : ExpressionVisitor
{
    private readonly StringBuilder _whereBuilder = new();
    private readonly List<object?> _parameters = new();
    private readonly int _databaseType;
    private int _paramIndex = 0;

    public QueryTranslator(int databaseType)
    {
        _databaseType = databaseType;
    }

    public (string WhereClause, object?[] Parameters) Translate(Expression<Func<T, bool>> predicate)
    {
        _whereBuilder.Clear();
        _parameters.Clear();
        _paramIndex = 0;
        
        Visit(predicate.Body);
        
        string whereClause = _whereBuilder.Length > 0 ? "WHERE " + _whereBuilder.ToString() : "";
        return (whereClause, _parameters.ToArray());
    }

    protected override Expression VisitBinary(BinaryExpression node)
    {
        // Handle logical AND/OR
        if (node.NodeType == ExpressionType.AndAlso || node.NodeType == ExpressionType.OrElse)
        {
            _whereBuilder.Append('(');
            Visit(node.Left);
            _whereBuilder.Append(node.NodeType == ExpressionType.AndAlso ? " AND " : " OR ");
            Visit(node.Right);
            _whereBuilder.Append(')');
            return node;
        }

        // For comparison operators, determine column and value
        var (leftColumn, leftValue, rightColumn, rightValue) = ExtractColumnsAndValues(node);
        
        string op = node.NodeType switch
        {
            ExpressionType.Equal => " = ",
            ExpressionType.NotEqual => " != ",
            ExpressionType.GreaterThan => " > ",
            ExpressionType.GreaterThanOrEqual => " >= ",
            ExpressionType.LessThan => " < ",
            ExpressionType.LessThanOrEqual => " <= ",
            _ => throw new NotSupportedException($"Binary operator {node.NodeType} is not yet supported.")
        };

        // Determine which side is column (property of T)
        bool leftIsColumn = leftColumn != null;
        bool rightIsColumn = rightColumn != null;

        if (leftIsColumn && !rightIsColumn)
        {
            // Column op value
            _whereBuilder.Append(leftColumn);
            _whereBuilder.Append(op);
            AppendParameter(rightValue);
        }
        else if (!leftIsColumn && rightIsColumn)
        {
            // Value op column (swap if operator is symmetric?)
            // For equality and inequality it's symmetric, but for >, < we need to flip operator.
            if (node.NodeType == ExpressionType.Equal || node.NodeType == ExpressionType.NotEqual)
            {
                _whereBuilder.Append(rightColumn);
                _whereBuilder.Append(op);
                AppendParameter(leftValue);
            }
            else
            {
                // Need to flip operator: value > column => column < value
                string flippedOp = FlipOperator(op);
                _whereBuilder.Append(rightColumn);
                _whereBuilder.Append(flippedOp);
                AppendParameter(leftValue);
            }
        }
        else if (leftIsColumn && rightIsColumn)
        {
            // Column op column (e.g., a.Id == b.Id) – both are properties of T (maybe same entity)
            _whereBuilder.Append(leftColumn);
            _whereBuilder.Append(op);
            _whereBuilder.Append(rightColumn);
        }
        else
        {
            // Both are values – evaluate and compare? Not typical in WHERE clauses.
            throw new NotSupportedException("Both sides of the binary expression are values; cannot generate SQL.");
        }
        
        return node;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    protected override Expression VisitUnary(UnaryExpression node)
    {
        if (node.NodeType == ExpressionType.Not)
        {
            _whereBuilder.Append("NOT (");
            Visit(node.Operand);
            _whereBuilder.Append(')');
            return node;
        }
        return base.VisitUnary(node);
    }

    protected override Expression VisitMethodCall(MethodCallExpression node)
    {
        // Handle Functions.Like() calls
        if (node.Method.DeclaringType?.Name == "Functions" && node.Method.Name == "Like")
        {
            // Functions.Like(property, pattern) or Functions.Like(property, pattern, escapeChar)
            if (node.Arguments.Count >= 2)
            {
                var matchExpression = node.Arguments[0];
                var patternExpression = node.Arguments[1];

                // Get column name
                string? column = null;
                if (IsEntityProperty(matchExpression))
                {
                    column = GetColumnName((MemberExpression)matchExpression);
                }
                else
                {
                    throw new NotSupportedException("Functions.Like() first argument must be an entity property");
                }

                // Get pattern value
                object? pattern = EvaluateExpression(patternExpression);

                _whereBuilder.Append(column);
                _whereBuilder.Append(" LIKE ");
                AppendParameter(pattern);

                // Handle optional escape character
                if (node.Arguments.Count == 3)
                {
                    object? escapeChar = EvaluateExpression(node.Arguments[2]);
                    _whereBuilder.Append(" ESCAPE ");
                    AppendParameter(escapeChar);
                }

                return node;
            }
        }

        // Handle string.Contains() - translate to LIKE
        if (node.Method.Name == "Contains" && node.Method.DeclaringType == typeof(string))
        {
            // property.Contains(value) => property LIKE '%value%'
            if (node.Object != null && IsEntityProperty(node.Object))
            {
                string column = GetColumnName((MemberExpression)node.Object);
                object? value = EvaluateExpression(node.Arguments[0]);

                _whereBuilder.Append(column);
                _whereBuilder.Append(" LIKE ");
                AppendParameter($"%{value}%");
                return node;
            }
        }

        // Handle string.StartsWith() - translate to LIKE
        if (node.Method.Name == "StartsWith" && node.Method.DeclaringType == typeof(string))
        {
            if (node.Object != null && IsEntityProperty(node.Object))
            {
                string column = GetColumnName((MemberExpression)node.Object);
                object? value = EvaluateExpression(node.Arguments[0]);

                _whereBuilder.Append(column);
                _whereBuilder.Append(" LIKE ");
                AppendParameter($"{value}%");
                return node;
            }
        }

        // Handle string.EndsWith() - translate to LIKE
        if (node.Method.Name == "EndsWith" && node.Method.DeclaringType == typeof(string))
        {
            if (node.Object != null && IsEntityProperty(node.Object))
            {
                string column = GetColumnName((MemberExpression)node.Object);
                object? value = EvaluateExpression(node.Arguments[0]);

                _whereBuilder.Append(column);
                _whereBuilder.Append(" LIKE ");
                AppendParameter($"%{value}");
                return node;
            }
        }

        return base.VisitMethodCall(node);
    }

    private (string? leftColumn, object? leftValue, string? rightColumn, object? rightValue) ExtractColumnsAndValues(BinaryExpression node)
    {
        string? leftColumn = null;
        object? leftValue = null;
        string? rightColumn = null;
        object? rightValue = null;

        // Check left side
        if (IsEntityProperty(node.Left))
        {
            leftColumn = GetColumnName((MemberExpression)node.Left);
        }
        else
        {
            leftValue = EvaluateExpression(node.Left);
        }

        // Check right side
        if (IsEntityProperty(node.Right))
        {
            rightColumn = GetColumnName((MemberExpression)node.Right);
        }
        else
        {
            rightValue = EvaluateExpression(node.Right);
        }

        return (leftColumn, leftValue, rightColumn, rightValue);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private bool IsEntityProperty(Expression expression)
    {
        // Check if expression is a MemberExpression accessing a property of T
        if (expression is MemberExpression member && member.Member.MemberType == System.Reflection.MemberTypes.Property)
        {
            // Determine if member.Expression is ParameterExpression of type T
            if (member.Expression is ParameterExpression param && param.Type == typeof(T))
                return true;
        }
        return false;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static string GetColumnName(MemberExpression member)
    {
        // Try to get [Column] attribute
        if (member.Member is PropertyInfo prop)
        {
            var columnAttr = prop.GetCustomAttribute<ColumnAttribute>();
            if (columnAttr != null)
                return columnAttr.Name;
        }
        // Fallback to property name
        return member.Member.Name;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void AppendParameter(object? value)
    {
        string paramName = DialectHelper.GetParameterName(_databaseType, _paramIndex++);
        _whereBuilder.Append(paramName);
        _parameters.Add(value);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static object? EvaluateExpression(Expression expression)
    {
        // Compile and evaluate the expression to a constant value.
        if (expression is ConstantExpression constant)
            return constant.Value;

        var lambda = Expression.Lambda<Func<object?>>(Expression.Convert(expression, typeof(object)));
        return lambda.Compile().Invoke();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static string FlipOperator(string op)
    {
        return op switch
        {
            " > " => " < ",
            " >= " => " <= ",
            " < " => " > ",
            " <= " => " >= ",
            _ => op // for = and != it's symmetric
        };
    }
}