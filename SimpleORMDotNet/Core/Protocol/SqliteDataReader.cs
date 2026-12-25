using SimpleORMDotNet.Core.Infrastructure;

namespace SimpleORMDotNet.Core.Protocol;

internal sealed class SqliteDataReader : IDataReader
{
    private readonly SqliteVfsEngine _vfs;

    public SqliteDataReader(SqliteVfsEngine vfs)
    {
        _vfs = vfs;
    }

    public async Task<bool> ReadAsync(CancellationToken ct)
    {
        // Minimal SQLite page reading logic
        var page = await _vfs.ReadPageAsync(2, ct); // Assume table starts at page 2
        var count = _vfs.GetCellCount(page);
        return count > 0; // Extremely simplified
    }

    public T GetValue<T>(int ordinal)
    {
        return default!;
    }

    public int FieldCount => 0;

    public string GetName(int ordinal) => $"Column{ordinal}";

    public void Dispose() { }
    public async ValueTask DisposeAsync() => await ValueTask.CompletedTask;
}
