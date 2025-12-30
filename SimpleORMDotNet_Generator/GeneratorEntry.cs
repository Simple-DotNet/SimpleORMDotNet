using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using System.Collections.Immutable;
using System.Linq;
using SimpleORMDotNet_Generator.Models;

namespace SimpleORMDotNet_Generator;

/// <summary>
/// Why this is 100% AOT Safe
/// Because this analysis happens during compilation, the "Reflection" is done by the compiler on your source code, not by the .NET runtime on your compiled binary.
/// </summary>
[Generator]
public class GeneratorEntry : IIncrementalGenerator
{
    private static readonly DiagnosticDescriptor InvalidEntityModelBuilderParameter = new DiagnosticDescriptor(
        id: "SORM001",
        title: "Invalid EntityModelBuilder method signature",
        messageFormat: "Method '{0}' decorated with [EntityModelBuilder] must have exactly one parameter of type EntityTypeBuilder<T>",
        category: "Usage",
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true);

    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        // STEP 1: Find all classes with the [StaticDbContext] attribute
        IncrementalValuesProvider<(ClassDeclarationSyntax? ClassDecl, SemanticModel SemanticModel)> distinctContexts = context.SyntaxProvider
            .CreateSyntaxProvider(
                predicate: (node, _) => IsSyntaxTargetForGeneration(node), 
                // Return a Tuple of (Syntax, SemanticModel)
                transform: (ctx, _) => (ClassDecl: GetSemanticTargetForGeneration(ctx), SemanticModel: ctx.SemanticModel))
            .Where(static m => m.ClassDecl is not null);

        // STEP 2: Register the source output
        // The 'RegisterSourceOutput' method is where we actually write the C# files.
        context.RegisterSourceOutput(distinctContexts, Execute);
    }

    // Fast check: Is this syntax node potentially a candidate?
    // We only care about Class Declarations with at least one Attribute.
    private static bool IsSyntaxTargetForGeneration(SyntaxNode node)
    {
        return node is ClassDeclarationSyntax { AttributeLists.Count: > 0 };
    }

    // Detailed check: Does the symbol actually have our specific attribute?
    // This runs only if the fast check passes.
    private static ClassDeclarationSyntax? GetSemanticTargetForGeneration(GeneratorSyntaxContext context)
    {
        var classDeclaration = (ClassDeclarationSyntax)context.Node;

        // Loop through attributes to find "StaticDbContext"
        foreach (var attributeList in classDeclaration.AttributeLists)
        {
            foreach (var attribute in attributeList.Attributes)
            {
                if (context.SemanticModel.GetSymbolInfo(attribute).Symbol is IMethodSymbol attributeSymbol)
                {
                    // Check the full name of the attribute
                    var attributeName = attributeSymbol.ContainingType.ToDisplayString();
                    if (attributeName == "SimpleORMDotNet.Attributes.StaticDbContextAttribute")
                    {
                        return classDeclaration;
                    }
                }
            }
        }

        return null;
    }
    
    private bool IsStaticSet(PropertyDeclarationSyntax prop, SemanticModel semanticModel)
    {
        var typeInfo = semanticModel.GetTypeInfo(prop.Type);
        var namedType = typeInfo.Type as INamedTypeSymbol;
        if (namedType == null) return false;
        // Check if the type is StaticSet<> or derived from it.
        return namedType.Name == "StaticSet" && namedType.ContainingNamespace?.ToDisplayString() == "SimpleORMDotNet";
    }

    private ITypeSymbol? GetGenericType(PropertyDeclarationSyntax prop, SemanticModel semanticModel)
    {
        // Use the Semantic Model to get the actual T in StaticSet<T>
        var typeInfo = semanticModel.GetTypeInfo(prop.Type);
        var namedType = typeInfo.Type as INamedTypeSymbol;
        return namedType?.TypeArguments[0]; // Returns the 'User' symbol
    }

    // The main execution logic (We will fill this in next)
    private void Execute(SourceProductionContext context, (ClassDeclarationSyntax? ClassDecl, SemanticModel SemanticModel) input)
    {
        ClassDeclarationSyntax? classDecl = input.ClassDecl;
        if (classDecl == null) return;
        
        SemanticModel semanticModel = input.SemanticModel;
        
        // 1. Get the Semantic Model to look up types
        // Note: In a real implementation, you'd pass the SemanticModel from the Transform phase
        // but for simplicity here we assume access to the compilation.
    
        // 2. Extract Database Type from Attribute
        // [StaticDbContext(DatabaseType.PostgreSql)] -> we want '1' or 'PostgreSql'
        int dbType = ExtractDatabaseType(classDecl, semanticModel);

        // 3. Find all StaticSet<T> properties
        List<EntityModel> entities = [];
        foreach (MemberDeclarationSyntax member in classDecl.Members)
        {
            if (member is PropertyDeclarationSyntax prop && IsStaticSet(prop, semanticModel))
            {
                // Pass the semanticModel here
                ITypeSymbol? entityType = GetGenericType(prop, semanticModel);
                if (entityType != null)
                {
                    entities.Add(AnalyzeEntity(entityType));
                }
            }
        }

        // 4. Find all configuration methods with [EntityModelBuilder]
        var configMethods = ExtractConfigurationMethods(classDecl, semanticModel, context);

        // 5. Extract DX attributes from context class
        var connectionPoolConfig = ExtractConnectionPoolConfig(classDecl, semanticModel);
        var leakDetectionConfig = ExtractLeakDetectionConfig(classDecl, semanticModel);

        var model = new ContextModel(classDecl.Identifier.Text, semanticModel.GetDeclaredSymbol(classDecl)?.ContainingNamespace.ToDisplayString() ?? "SimpleORMDotNet.Generated", dbType, entities, configMethods)
        {
            ConnectionPool = connectionPoolConfig,
            LeakDetection = leakDetectionConfig
        };

        // 5. Generate the source code
        var code = SourceEmitter.Build(model);
        context.AddSource($"{classDecl.Identifier.Text}.g.cs", code);
    }
    
    private EntityModel AnalyzeEntity(ITypeSymbol entitySymbol)
    {
        var properties = entitySymbol.GetMembers()
            .OfType<IPropertySymbol>()
            .Select(ExtractPropertyModel)
            .ToList();

        // Extract DX attributes from entity
        var softDeleteConfig = ExtractSoftDeleteConfig(entitySymbol);
        var auditableConfig = ExtractAuditableConfig(entitySymbol);

        return new EntityModel(
            entitySymbol.Name,
            entitySymbol.ContainingNamespace.ToDisplayString(),
            entitySymbol.ToDisplayString(),
            properties)
        {
            SoftDelete = softDeleteConfig,
            Auditable = auditableConfig
        };
    }

    private PropertyModel ExtractPropertyModel(IPropertySymbol p)
    {
        var attributes = p.GetAttributes();
        bool isPrimaryKey = attributes.Any(a => a.AttributeClass?.Name == "PrimaryKeyAttribute");
        var columnAttr = attributes.FirstOrDefault(a => a.AttributeClass?.Name == "ColumnAttribute");
        string? columnName = columnAttr?.ConstructorArguments.Length > 0 ? columnAttr.ConstructorArguments[0].Value?.ToString() : null;
        
        var requiredAttr = attributes.FirstOrDefault(a => a.AttributeClass?.Name == "RequiredAttribute");
        bool isRequired = requiredAttr != null;
        
        var maxLengthAttr = attributes.FirstOrDefault(a => a.AttributeClass?.Name == "MaxLengthAttribute");
        int? maxLength = null;
        if (maxLengthAttr?.ConstructorArguments.Length > 0 && maxLengthAttr.ConstructorArguments[0].Value is int lengthVal)
        {
            maxLength = lengthVal;
        }
        
        var rangeAttr = attributes.FirstOrDefault(a => a.AttributeClass?.Name == "RangeAttribute");
        (double Min, double Max)? range = null;
        if (rangeAttr?.ConstructorArguments.Length >= 2)
        {
            var minArg = rangeAttr.ConstructorArguments[0];
            var maxArg = rangeAttr.ConstructorArguments[1];
            if (minArg.Value is double minVal && maxArg.Value is double maxVal)
                range = (minVal, maxVal);
        }
        
        var emailAttr = attributes.FirstOrDefault(a => a.AttributeClass?.Name == "EmailAddressAttribute");
        bool isEmail = emailAttr != null;
        
        var regexAttr = attributes.FirstOrDefault(a => a.AttributeClass?.Name == "RegularExpressionAttribute");
        string? regexPattern = null;
        if (regexAttr?.ConstructorArguments.Length > 0)
        {
            regexPattern = regexAttr.ConstructorArguments[0].Value?.ToString();
        }

        // Database constraint attributes
        var uniqueAttr = attributes.FirstOrDefault(a => a.AttributeClass?.Name == "UniqueAttribute");
        bool isUnique = uniqueAttr != null;

        var indexAttr = attributes.FirstOrDefault(a => a.AttributeClass?.Name == "IndexAttribute");
        string? indexName = null;
        bool isIndexed = false;
        bool indexIsUnique = false;
        if (indexAttr != null)
        {
            isIndexed = true;
            // Constructor argument: name (string)
            if (indexAttr.ConstructorArguments.Length > 0 && indexAttr.ConstructorArguments[0].Value is string name)
            {
                indexName = name;
            }
            // Named argument: IsUnique (bool)
            var isUniqueNamed = indexAttr.NamedArguments.FirstOrDefault(arg => arg.Key == "IsUnique");
            if (isUniqueNamed.Value.Value is bool uniqueValue)
            {
                indexIsUnique = uniqueValue;
            }
        }

        var foreignKeyAttr = attributes.FirstOrDefault(a => a.AttributeClass?.Name == "ForeignKeyAttribute");
        string? foreignKeyTable = null;
        string? foreignKeyColumn = null;
        if (foreignKeyAttr != null && foreignKeyAttr.ConstructorArguments.Length >= 2)
        {
            if (foreignKeyAttr.ConstructorArguments[0].Value is string table)
                foreignKeyTable = table;
            if (foreignKeyAttr.ConstructorArguments[1].Value is string column)
                foreignKeyColumn = column;
        }

        var checkAttr = attributes.FirstOrDefault(a => a.AttributeClass?.Name == "CheckAttribute");
        string? checkConstraint = null;
        if (checkAttr?.ConstructorArguments.Length > 0 && checkAttr.ConstructorArguments[0].Value is string expr)
        {
            checkConstraint = expr;
        }

        var defaultValueAttr = attributes.FirstOrDefault(a => a.AttributeClass?.Name == "DefaultValueAttribute");
        string? defaultValue = null;
        if (defaultValueAttr?.ConstructorArguments.Length > 0 && defaultValueAttr.ConstructorArguments[0].Value is string defaultValueStr)
        {
            defaultValue = defaultValueStr;
        }

        var encryptedAttr = attributes.FirstOrDefault(a => a.AttributeClass?.Name == "EncryptedAttribute");
        bool isEncrypted = encryptedAttr != null;

        var jsonColumnAttr = attributes.FirstOrDefault(a => a.AttributeClass?.Name == "JsonColumnAttribute");
        bool isJsonColumn = jsonColumnAttr != null;

        var timestampAttr = attributes.FirstOrDefault(a => a.AttributeClass?.Name == "TimestampAttribute");
        bool isTimestamp = timestampAttr != null;

        var databaseGeneratedAttr = attributes.FirstOrDefault(a => a.AttributeClass?.Name == "DatabaseGeneratedAttribute");
        DatabaseGeneratedOption generatedOption = DatabaseGeneratedOption.None;
        if (databaseGeneratedAttr?.ConstructorArguments.Length > 0 && databaseGeneratedAttr.ConstructorArguments[0].Value is int optionValue)
        {
            generatedOption = (DatabaseGeneratedOption)optionValue;
        }

        // Relationship attributes
        var oneToManyAttr = attributes.FirstOrDefault(a => a.AttributeClass?.Name == "OneToManyAttribute");
        var manyToOneAttr = attributes.FirstOrDefault(a => a.AttributeClass?.Name == "ManyToOneAttribute");
        var oneToOneAttr = attributes.FirstOrDefault(a => a.AttributeClass?.Name == "OneToOneAttribute");
        var manyToManyAttr = attributes.FirstOrDefault(a => a.AttributeClass?.Name == "ManyToManyAttribute");

        RelationshipType relationship = RelationshipType.None;
        string? targetEntityType = null;
        string? joinTable = null;

        string? ExtractTypeName(AttributeData attr)
        {
            if (attr.ConstructorArguments.Length > 0 && attr.ConstructorArguments[0].Value is ITypeSymbol typeSymbol)
            {
                return typeSymbol.ToDisplayString();
            }
            return null;
        }

        if (oneToManyAttr != null)
        {
            relationship = RelationshipType.OneToMany;
            targetEntityType = ExtractTypeName(oneToManyAttr);
        }
        else if (manyToOneAttr != null)
        {
            relationship = RelationshipType.ManyToOne;
            targetEntityType = ExtractTypeName(manyToOneAttr);
        }
        else if (oneToOneAttr != null)
        {
            relationship = RelationshipType.OneToOne;
            targetEntityType = ExtractTypeName(oneToOneAttr);
        }
        else if (manyToManyAttr != null)
        {
            relationship = RelationshipType.ManyToMany;
            targetEntityType = ExtractTypeName(manyToManyAttr);
            // second constructor argument is join table name
            if (manyToManyAttr.ConstructorArguments.Length >= 2 && manyToManyAttr.ConstructorArguments[1].Value is string joinTableName)
            {
                joinTable = joinTableName;
            }
        }

        bool isIgnored = relationship != RelationshipType.None;
        return new PropertyModel(p.Name, p.Type.ToDisplayString(), isPrimaryKey)
        {
            ColumnName = columnName,
            IsRequired = isRequired,
            MaxLength = maxLength,
            Range = range,
            IsEmail = isEmail,
            RegexPattern = regexPattern,
            IsUnique = isUnique,
            IndexName = indexName,
            IsIndexed = isIndexed,
            ForeignKeyTable = foreignKeyTable,
            ForeignKeyColumn = foreignKeyColumn,
            CheckConstraint = checkConstraint,
            DefaultValue = defaultValue,
            IsEncrypted = isEncrypted,
            IsJsonColumn = isJsonColumn,
            IsTimestamp = isTimestamp,
            GeneratedOption = generatedOption,
            IsComputed = generatedOption == DatabaseGeneratedOption.Computed,
            Relationship = relationship,
            TargetEntityType = targetEntityType,
            JoinTable = joinTable,
            IsIgnored = isIgnored
        };
    }
    
    private int ExtractDatabaseType(ClassDeclarationSyntax classDecl, SemanticModel semanticModel)
    {
        AttributeSyntax? attribute = classDecl.AttributeLists
            .SelectMany(x => x.Attributes)
            .FirstOrDefault(a => a.Name.ToString().Contains("StaticDbContext"));

        if (attribute?.ArgumentList?.Arguments.Count > 0)
        {
            AttributeArgumentSyntax arg = attribute.ArgumentList.Arguments[0];
            Optional<object?> constantValue = semanticModel.GetConstantValue(arg.Expression);
        
            if (constantValue is { HasValue: true, Value: int typeValue })
            {
                return typeValue; // 0 = Sqlite, 1 = PostgreSql, etc.
            }
        }
        return 0; // Default to Sqlite
    }

    private List<ConfigurationMethodModel> ExtractConfigurationMethods(ClassDeclarationSyntax classDecl, SemanticModel semanticModel, SourceProductionContext context)
    {
        var configMethods = new List<ConfigurationMethodModel>();
        foreach (var member in classDecl.Members)
        {
            if (member is MethodDeclarationSyntax method)
            {
                var methodSymbol = semanticModel.GetDeclaredSymbol(method);
                if (methodSymbol == null) continue;

                var entityModelBuilderAttr = methodSymbol.GetAttributes()
                    .FirstOrDefault(a => a.AttributeClass?.ToDisplayString() == "SimpleORMDotNet.Attributes.EntityModelBuilderAttribute");
                if (entityModelBuilderAttr == null) continue;

                // Parse attribute arguments
                string? tableName = null;
                string? schema = null;
                // first constructor argument is table name (optional)
                if (entityModelBuilderAttr.ConstructorArguments.Length > 0)
                {
                    var firstArg = entityModelBuilderAttr.ConstructorArguments[0];
                    if (firstArg.Value is string tableNameValue)
                        tableName = tableNameValue;
                }
                // named arguments
                foreach (var namedArg in entityModelBuilderAttr.NamedArguments)
                {
                    if (namedArg.Key == "Schema" && namedArg.Value.Value is string schemaValue)
                        schema = schemaValue;
                }

                // Determine entity type from method's parameter
                if (method.ParameterList.Parameters.Count != 1)
                {
                    context.ReportDiagnostic(Diagnostic.Create(
                        InvalidEntityModelBuilderParameter,
                        method.GetLocation(),
                        method.Identifier.Text));
                    continue;
                }
                var param = method.ParameterList.Parameters[0];
                var paramType = semanticModel.GetTypeInfo(param.Type!).Type as INamedTypeSymbol;
                if (paramType == null || paramType.Name != "EntityTypeBuilder" || paramType.TypeArguments.Length != 1)
                {
                    context.ReportDiagnostic(Diagnostic.Create(
                        InvalidEntityModelBuilderParameter,
                        method.GetLocation(),
                        method.Identifier.Text));
                    continue;
                }
                var entityType = paramType.TypeArguments[0];
                string entityTypeFullName = entityType.ToDisplayString();

                configMethods.Add(new ConfigurationMethodModel(
                    method.Identifier.Text,
                    entityTypeFullName,
                    tableName,
                    schema));
            }
        }
        return configMethods;
    }

    private ConnectionPoolConfig? ExtractConnectionPoolConfig(ClassDeclarationSyntax classDecl, SemanticModel semanticModel)
    {
        var classSymbol = semanticModel.GetDeclaredSymbol(classDecl);
        if (classSymbol == null) return null;

        var attr = classSymbol.GetAttributes()
            .FirstOrDefault(a => a.AttributeClass?.Name == "ConnectionPoolAttribute");
        if (attr == null) return null;

        int maxSize = 0;
        int minIdleSize = 2;
        int connectionTimeoutSeconds = 30;
        int idleTimeoutMinutes = 10;
        int healthCheckIntervalSeconds = 60;

        foreach (var namedArg in attr.NamedArguments)
        {
            if (namedArg.Value.Value == null) continue;
            switch (namedArg.Key)
            {
                case "MaxSize": maxSize = (int)namedArg.Value.Value; break;
                case "MinIdleSize": minIdleSize = (int)namedArg.Value.Value; break;
                case "ConnectionTimeoutSeconds": connectionTimeoutSeconds = (int)namedArg.Value.Value; break;
                case "IdleTimeoutMinutes": idleTimeoutMinutes = (int)namedArg.Value.Value; break;
                case "HealthCheckIntervalSeconds": healthCheckIntervalSeconds = (int)namedArg.Value.Value; break;
            }
        }

        return new ConnectionPoolConfig(maxSize, minIdleSize, connectionTimeoutSeconds, idleTimeoutMinutes, healthCheckIntervalSeconds);
    }

    private ConnectionLeakDetectionConfig? ExtractLeakDetectionConfig(ClassDeclarationSyntax classDecl, SemanticModel semanticModel)
    {
        var classSymbol = semanticModel.GetDeclaredSymbol(classDecl);
        if (classSymbol == null) return null;

        var attr = classSymbol.GetAttributes()
            .FirstOrDefault(a => a.AttributeClass?.Name == "DetectConnectionLeaksAttribute");
        if (attr == null) return null;

        int warningTimeoutSeconds = 30;
        string logLevel = "Warning";
        bool includeStackTrace = true;

        foreach (var namedArg in attr.NamedArguments)
        {
            if (namedArg.Value.Value == null) continue;
            switch (namedArg.Key)
            {
                case "WarningTimeoutSeconds": warningTimeoutSeconds = (int)namedArg.Value.Value; break;
                case "LogLevel": logLevel = namedArg.Value.Value.ToString(); break;
                case "IncludeStackTrace": includeStackTrace = (bool)namedArg.Value.Value; break;
            }
        }

        return new ConnectionLeakDetectionConfig(warningTimeoutSeconds, logLevel, includeStackTrace);
    }

    private SoftDeleteConfig? ExtractSoftDeleteConfig(ITypeSymbol entitySymbol)
    {
        var attr = entitySymbol.GetAttributes()
            .FirstOrDefault(a => a.AttributeClass?.Name == "SoftDeleteAttribute");
        if (attr == null) return null;

        string columnName = "IsDeleted";
        bool trackDeletedAt = false;
        string deletedAtColumnName = "DeletedAt";
        bool trackDeletedBy = false;
        string deletedByColumnName = "DeletedBy";

        foreach (var namedArg in attr.NamedArguments)
        {
            if (namedArg.Value.Value == null) continue;
            switch (namedArg.Key)
            {
                case "ColumnName": columnName = (string)namedArg.Value.Value; break;
                case "TrackDeletedAt": trackDeletedAt = (bool)namedArg.Value.Value; break;
                case "DeletedAtColumnName": deletedAtColumnName = (string)namedArg.Value.Value; break;
                case "TrackDeletedBy": trackDeletedBy = (bool)namedArg.Value.Value; break;
                case "DeletedByColumnName": deletedByColumnName = (string)namedArg.Value.Value; break;
            }
        }

        return new SoftDeleteConfig(columnName, trackDeletedAt, deletedAtColumnName, trackDeletedBy, deletedByColumnName);
    }

    private AuditableConfig? ExtractAuditableConfig(ITypeSymbol entitySymbol)
    {
        var attr = entitySymbol.GetAttributes()
            .FirstOrDefault(a => a.AttributeClass?.Name == "AuditableAttribute");
        if (attr == null) return null;

        bool trackCreatedAt = true;
        string createdAtColumnName = "CreatedAt";
        bool trackUpdatedAt = true;
        string updatedAtColumnName = "UpdatedAt";
        bool trackCreatedBy = false;
        string createdByColumnName = "CreatedBy";
        bool trackUpdatedBy = false;
        string updatedByColumnName = "UpdatedBy";

        foreach (var namedArg in attr.NamedArguments)
        {
            if (namedArg.Value.Value == null) continue;
            switch (namedArg.Key)
            {
                case "TrackCreatedAt": trackCreatedAt = (bool)namedArg.Value.Value; break;
                case "CreatedAtColumnName": createdAtColumnName = (string)namedArg.Value.Value; break;
                case "TrackUpdatedAt": trackUpdatedAt = (bool)namedArg.Value.Value; break;
                case "UpdatedAtColumnName": updatedAtColumnName = (string)namedArg.Value.Value; break;
                case "TrackCreatedBy": trackCreatedBy = (bool)namedArg.Value.Value; break;
                case "CreatedByColumnName": createdByColumnName = (string)namedArg.Value.Value; break;
                case "TrackUpdatedBy": trackUpdatedBy = (bool)namedArg.Value.Value; break;
                case "UpdatedByColumnName": updatedByColumnName = (string)namedArg.Value.Value; break;
            }
        }

        return new AuditableConfig(trackCreatedAt, createdAtColumnName, trackUpdatedAt, updatedAtColumnName,
            trackCreatedBy, createdByColumnName, trackUpdatedBy, updatedByColumnName);
    }

}