namespace SimpleORMDotNet_Generator.Models;

internal record EntityModel(
    string Name, 
    string Namespace, 
    string FullName, 
    List<PropertyModel> Properties);