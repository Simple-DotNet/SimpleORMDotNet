namespace SimpleORMDotNet_Generator.Models;

internal record EntityModel(
    string Name,
    string Namespace,
    string FullName,
    List<PropertyModel> Properties)
{
    // Soft delete configuration from [SoftDelete] attribute
    public SoftDeleteConfig? SoftDelete { get; init; }

    // Auditable configuration from [Auditable] attribute
    public AuditableConfig? Auditable { get; init; }
}

internal record SoftDeleteConfig(
    string ColumnName,
    bool TrackDeletedAt,
    string DeletedAtColumnName,
    bool TrackDeletedBy,
    string DeletedByColumnName);

internal record AuditableConfig(
    bool TrackCreatedAt,
    string CreatedAtColumnName,
    bool TrackUpdatedAt,
    string UpdatedAtColumnName,
    bool TrackCreatedBy,
    string CreatedByColumnName,
    bool TrackUpdatedBy,
    string UpdatedByColumnName);