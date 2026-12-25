using System;

namespace SimpleORMDotNet;

/// <summary>
/// Provides database functions for use in LINQ expressions.
/// Similar to EF.Functions in Entity Framework Core.
/// These methods are translated to database-specific SQL by the query translator.
/// </summary>
public static class Functions
{
    /// <summary>
    /// Translates to SQL LIKE operation. Use % for wildcard matching.
    /// Example: Functions.Like(user.Name, "John%") translates to: Name LIKE 'John%'
    /// </summary>
    /// <param name="matchExpression">The value to test</param>
    /// <param name="pattern">The pattern to match against (use % for wildcards)</param>
    /// <returns>True if the value matches the pattern</returns>
    /// <exception cref="InvalidOperationException">If called outside of a LINQ expression</exception>
    public static bool Like(string matchExpression, string pattern)
    {
        throw new InvalidOperationException(
            $"{nameof(Like)} is only intended for use in LINQ expressions and will be translated to SQL LIKE. " +
            "It cannot be evaluated client-side.");
    }

    /// <summary>
    /// Translates to SQL LIKE operation with custom escape character.
    /// Example: Functions.Like(user.Name, "John%", "\\") translates to: Name LIKE 'John%' ESCAPE '\'
    /// </summary>
    /// <param name="matchExpression">The value to test</param>
    /// <param name="pattern">The pattern to match against (use % for wildcards)</param>
    /// <param name="escapeCharacter">The escape character for literal % or _ in the pattern</param>
    /// <returns>True if the value matches the pattern</returns>
    /// <exception cref="InvalidOperationException">If called outside of a LINQ expression</exception>
    public static bool Like(string matchExpression, string pattern, string escapeCharacter)
    {
        throw new InvalidOperationException(
            $"{nameof(Like)} is only intended for use in LINQ expressions and will be translated to SQL LIKE. " +
            "It cannot be evaluated client-side.");
    }

    /// <summary>
    /// Translates to SQL LOWER() function.
    /// Example: Functions.Lower(user.Name) translates to: LOWER(Name)
    /// Note: For most scenarios, use string.ToLower() which is also translated to SQL.
    /// </summary>
    public static string Lower(string value)
    {
        throw new InvalidOperationException(
            $"{nameof(Lower)} is only intended for use in LINQ expressions and will be translated to SQL LOWER. " +
            "It cannot be evaluated client-side. Use string.ToLower() for client evaluation.");
    }

    /// <summary>
    /// Translates to SQL UPPER() function.
    /// Example: Functions.Upper(user.Name) translates to: UPPER(Name)
    /// Note: For most scenarios, use string.ToUpper() which is also translated to SQL.
    /// </summary>
    public static string Upper(string value)
    {
        throw new InvalidOperationException(
            $"{nameof(Upper)} is only intended for use in LINQ expressions and will be translated to SQL UPPER. " +
            "It cannot be evaluated client-side. Use string.ToUpper() for client evaluation.");
    }

    /// <summary>
    /// Translates to SQL CONCAT() function.
    /// Example: Functions.Concat(user.FirstName, " ", user.LastName) translates to: CONCAT(FirstName, ' ', LastName)
    /// Note: For most scenarios, use string concatenation (+) which is also translated to SQL.
    /// </summary>
    public static string Concat(params string[] values)
    {
        throw new InvalidOperationException(
            $"{nameof(Concat)} is only intended for use in LINQ expressions and will be translated to SQL CONCAT. " +
            "It cannot be evaluated client-side. Use string concatenation (+) for client evaluation.");
    }
}
