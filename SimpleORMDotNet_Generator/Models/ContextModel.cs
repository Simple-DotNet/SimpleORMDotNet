namespace SimpleORMDotNet_Generator.Models;

internal record ContextModel(
    string Name,
    string Namespace,
    int DatabaseType, // 0 = Sqlite, 1 = Postgres, etc.
    List<EntityModel> Entities,
    List<ConfigurationMethodModel> ConfigurationMethods);