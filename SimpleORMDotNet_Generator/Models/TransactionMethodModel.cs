namespace SimpleORMDotNet_Generator.Models;

internal record TransactionMethodModel(
    string Name,
    string ReturnType,
    List<ParameterModel> Parameters,
    IsolationLevel IsolationLevel,
    int TimeoutSeconds);

internal record ParameterModel(string Name, string Type);

internal enum IsolationLevel
{
    ReadUncommitted,
    ReadCommitted,
    RepeatableRead,
    Serializable,
    Snapshot
}