using System.Text;
using SimpleORMDotNet_Generator.Models;
using System.Linq;

namespace SimpleORMDotNet_Generator;

internal static class SqlGenerator
{
    public static string GenerateInsert(EntityModel entity, int dbType)
    {
        var cols = entity.Properties.Where(p => !p.IsPrimaryKey && !p.IsIgnored).ToList();
        var colNames = string.Join(", ", cols.Select(p => p.Name));
        var pNames = string.Join(", ", cols.Select((_, i) => DialectHelper.GetParameterName(dbType, i)));

        var sql = $"INSERT INTO {entity.Name} ({colNames}) VALUES ({pNames})";
        
        // Database-specific returning clause for generated primary key
        string returningClause = GetInsertReturningClause(dbType, entity);
        if (!string.IsNullOrEmpty(returningClause))
            sql += " " + returningClause;
        
        return sql;
    }
    
    private static string GetInsertReturningClause(int dbType, EntityModel entity)
    {
        // Find primary key column (assume first one)
        var pk = entity.Properties.FirstOrDefault(p => p.IsPrimaryKey);
        if (pk == null) return string.Empty;
        
        return dbType switch
        {
            // PostgreSQL
            1 => $"RETURNING {pk.Name};",
            
            // SQL Server / Azure SQL
            6 => $"OUTPUT INSERTED.{pk.Name};",
            
            // Oracle (simplified)
            2 => $"RETURNING {pk.Name} INTO ?;",
            
            // MySQL / Aurora - we could add a SELECT LAST_INSERT_ID() but that's a separate query.
            // For now, no returning clause.
            _ => string.Empty
        };
    }
    
    public static string GenerateHydrator(EntityModel entity)
    {
        StringBuilder sb = new StringBuilder();
        sb.AppendLine($"                {entity.FullName} item = new {entity.FullName}();");

        var mappedProps = entity.Properties.Where(p => !p.IsIgnored).ToList();
        for (int i = 0; i < mappedProps.Count; i++)
        {
            PropertyModel prop = mappedProps[i];
            // Using our new IDataReader.GetValue<T>
            sb.AppendLine($"                item.{prop.Name} = reader.GetValue<{prop.ColumnType}>({i});");
        }

        // Don't return here - caller will add item to list and continue loop
        return sb.ToString();
    }
}