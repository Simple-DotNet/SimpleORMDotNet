namespace SimpleORMDotNet_Generator.Models;

internal record ConfigurationMethodModel(
    string MethodName,
    string EntityTypeFullName,
    string? TableName,
    string? Schema);