using System.Net.Sockets;
using SimpleORMDotNet.Core.Infrastructure;

namespace SimpleORMDotNet.Core.Protocol;

internal sealed class PostgresDataReader : IDataReader
{
    private readonly ProtocolReader _reader;
    private int _fieldCount;

    public PostgresDataReader(NetworkStream stream)
    {
        _reader = new ProtocolReader(stream);
    }

    public async Task<bool> ReadAsync(CancellationToken ct)
    {
        while (true)
        {
            byte msgType = await _reader.ReadByteAsync(ct);
            int length = await _reader.ReadInt32Async(ct);

            switch (msgType)
            {
                case (byte)'T': // RowDescription
                    _fieldCount = await _reader.ReadInt16Async(ct);
                    for (int i = 0; i < _fieldCount; i++)
                    {
                        // Skip field details for now
                        await _reader.ReadStringAsync(100, ct); // Fake skip
                    }
                    break;
                case (byte)'D': // DataRow
                    return true;
                case (byte)'C': // CommandComplete
                case (byte)'Z': // ReadyForQuery
                    return false;
            }
        }
    }

    public T GetValue<T>(int ordinal)
    {
        // Placeholder for actual decoding logic
        return default!;
    }

    public int FieldCount => _fieldCount;

    public string GetName(int ordinal)
    {
        // TODO: Store actual column names from RowDescription message
        return $"Column{ordinal}";
    }

    public void Dispose() { }
    public async ValueTask DisposeAsync() => await ValueTask.CompletedTask;
}
