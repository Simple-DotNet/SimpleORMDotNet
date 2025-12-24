using System;
using System.Collections.Generic;
using System.Linq;

namespace SimpleORMDotNet
{
    /// <summary>
    /// Provides a simple fluent API for configuring the database model.
    /// </summary>
    public class ModelBuilder
    {
        private readonly Dictionary<Type, EntityTypeBuilder> _entities = new();

        /// <summary>
        /// Returns an entity type builder for the specified entity type.
        /// </summary>
        /// <typeparam name="TEntity">The entity type to configure.</typeparam>
        /// <returns>An entity type builder.</returns>
        public virtual EntityTypeBuilder<TEntity> Entity<TEntity>() where TEntity : class
        {
            var type = typeof(TEntity);
            if (!_entities.TryGetValue(type, out var builder))
            {
                builder = new EntityTypeBuilder<TEntity>();
                _entities[type] = builder;
            }
            return (EntityTypeBuilder<TEntity>)builder;
        }

        /// <summary>
        /// Retrieves all seed data configured in the model.
        /// </summary>
        /// <returns>A dictionary mapping entity types to their seed data.</returns>
        internal Dictionary<Type, List<object>> GetSeedData()
        {
            var result = new Dictionary<Type, List<object>>();
            foreach (var kvp in _entities)
            {
                var seedData = kvp.Value.SeedData;
                if (seedData.Count > 0)
                {
                    result[kvp.Key] = seedData.ToList();
                }
            }
            return result;
        }
    }

    /// <summary>
    /// Base class for entity type builders.
    /// </summary>
    public abstract class EntityTypeBuilder
    {
        private readonly List<object> _seedData = new();

        internal IReadOnlyList<object> SeedData => _seedData;

        internal void AddSeedData(object entity)
        {
            _seedData.Add(entity);
        }
    }

    /// <summary>
    /// Provides configuration for an entity type.
    /// </summary>
    /// <typeparam name="TEntity">The entity type being configured.</typeparam>
    public class EntityTypeBuilder<TEntity> : EntityTypeBuilder where TEntity : class
    {
        private string? _tableName;
        private string? _schema;
        /// <summary>
        /// Configures a property of the entity.
        /// </summary>
        /// <typeparam name="TProperty">The property type.</typeparam>
        /// <param name="propertySelector">A lambda expression representing the property.</param>
        /// <returns>A property builder for further configuration.</returns>
        public virtual PropertyBuilder Property<TProperty>(Func<TEntity, TProperty> propertySelector)
        {
            // Placeholder - actual implementation would extract property name and store configuration
            return new PropertyBuilder();
        }

        /// <summary>
        /// Configures the table name and schema for the entity.
        /// </summary>
        /// <param name="tableName">The name of the table.</param>
        /// <param name="schema">The schema of the table (optional).</param>
        /// <returns>The same builder instance for chaining.</returns>
        public virtual EntityTypeBuilder<TEntity> ToTable(string tableName, string? schema = null)
        {
            _tableName = tableName;
            _schema = schema;
            return this;
        }

        /// <summary>
        /// Configures seed data for the entity.
        /// </summary>
        /// <param name="data">The seed data to insert into the database.</param>
        /// <returns>The same builder instance for chaining.</returns>
        public virtual EntityTypeBuilder<TEntity> HasData(params TEntity[] data)
        {
            foreach (var entity in data)
            {
                AddSeedData(entity);
            }
            return this;
        }
    }

    /// <summary>
    /// Provides configuration for a property.
    /// </summary>
    public class PropertyBuilder
    {
        /// <summary>
        /// Configures the maximum length of the property.
        /// </summary>
        /// <param name="maxLength">The maximum length.</param>
        /// <returns>The same builder instance.</returns>
        public virtual PropertyBuilder HasMaxLength(int maxLength) => this;

        /// <summary>
        /// Configures the property as required.
        /// </summary>
        /// <returns>The same builder instance.</returns>
        public virtual PropertyBuilder IsRequired() => this;

        /// <summary>
        /// Configures the column name for the property.
        /// </summary>
        /// <param name="name">The column name.</param>
        /// <returns>The same builder instance.</returns>
        public virtual PropertyBuilder HasColumnName(string name) => this;

        /// <summary>
        /// Configures a unique constraint on the property.
        /// </summary>
        /// <returns>The same builder instance.</returns>
        public virtual PropertyBuilder IsUnique() => this;

        /// <summary>
        /// Configures a database index on the property.
        /// </summary>
        /// <param name="indexName">Optional index name.</param>
        /// <returns>The same builder instance.</returns>
        public virtual PropertyBuilder HasIndex(string? indexName = null) => this;

        /// <summary>
        /// Configures a foreign key relationship.
        /// </summary>
        /// <param name="table">The referenced table.</param>
        /// <param name="column">The referenced column.</param>
        /// <returns>The same builder instance.</returns>
        public virtual PropertyBuilder HasForeignKey(string table, string column) => this;

        /// <summary>
        /// Configures a default value for the property.
        /// </summary>
        /// <param name="value">The default value SQL expression.</param>
        /// <returns>The same builder instance.</returns>
        public virtual PropertyBuilder HasDefaultValue(string value) => this;

        /// <summary>
        /// Configures a check constraint for the property.
        /// </summary>
        /// <param name="expression">The check constraint SQL expression.</param>
        /// <returns>The same builder instance.</returns>
        public virtual PropertyBuilder HasCheckConstraint(string expression) => this;
    }
}