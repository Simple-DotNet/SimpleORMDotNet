namespace SimpleORMDotNet;

/// <summary>
/// Exception thrown when entity validation fails.
/// </summary>
public class ValidationException : Exception
{
    public ValidationException() { }
    public ValidationException(string message) : base(message) { }
    public ValidationException(string message, Exception inner) : base(message, inner) { }
    
    /// <summary>
    /// Initializes a new instance of the <see cref="ValidationException"/> class with a help link.
    /// </summary>
    /// <param name="message">The error message.</param>
    /// <param name="helpLink">A URL or identifier linking to additional help information.</param>
    public ValidationException(string message, string helpLink) : base(message)
    {
        HelpLink = helpLink;
    }
    
    /// <summary>
    /// Initializes a new instance of the <see cref="ValidationException"/> class with a help link and inner exception.
    /// </summary>
    /// <param name="message">The error message.</param>
    /// <param name="helpLink">A URL or identifier linking to additional help information.</param>
    /// <param name="inner">The inner exception.</param>
    public ValidationException(string message, string helpLink, Exception inner) : base(message, inner)
    {
        HelpLink = helpLink;
    }
}