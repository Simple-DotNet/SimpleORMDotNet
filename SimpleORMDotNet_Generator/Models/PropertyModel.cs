namespace SimpleORMDotNet_Generator.Models;

internal enum RelationshipType
{
    None,
    OneToMany,
    ManyToOne,
    OneToOne,
    ManyToMany
}

internal enum DatabaseGeneratedOption
{
    None,
    Identity,
    Computed
}

internal record PropertyModel(string Name, string ColumnType, bool IsPrimaryKey)
{
    public string? ColumnName { get; init; }
    public bool IsRequired { get; init; }
    public int? MaxLength { get; init; }
    public (double Min, double Max)? Range { get; init; }
    public bool IsEmail { get; init; }
    public string? RegexPattern { get; init; }
    public bool IsUnique { get; init; }
    public string? IndexName { get; init; }
    public bool IsIndexed { get; init; }
    public string? ForeignKeyTable { get; init; }
    public string? ForeignKeyColumn { get; init; }
    public string? CheckConstraint { get; init; }
    public string? DefaultValue { get; init; }
    public bool IsIgnored { get; init; }
    public bool IsComputed { get; init; }
    public bool IsEncrypted { get; init; }
    public bool IsJsonColumn { get; init; }
    public bool IsTimestamp { get; init; }
    public DatabaseGeneratedOption GeneratedOption { get; init; }
    public string? ColumnTypeOverride { get; init; }
    public int? ColumnOrder { get; init; }
    public RelationshipType Relationship { get; init; } = RelationshipType.None;
    public string? TargetEntityType { get; init; }
    public string? JoinTable { get; init; }
}