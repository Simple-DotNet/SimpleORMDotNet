using SimpleORMDotNet.Core.Infrastructure;
using System.Buffers.Binary;
using System.Text;

namespace SimpleORMDotNet.Core.Protocol;

internal sealed class MySqlDataReader : IDataReader
{
    private readonly List<Dictionary<string, object?>> _rows = new();
    private readonly List<string> _columnNames = new();
    private int _currentRow = -1;

    public MySqlDataReader(byte[] resultPacket)
    {
        ParseResultSet(resultPacket);
    }

    private void ParseResultSet(byte[] data)
    {
        int offset = 0;

        // Column count (length-encoded integer)
        int columnCount = (int)ReadLengthEncodedInteger(data, ref offset);

        // Read column definitions (simplified - just get names)
        for (int i = 0; i < columnCount; i++)
        {
            // Skip catalog, schema, table, org_table
            SkipLengthEncodedString(data, ref offset); // catalog
            SkipLengthEncodedString(data, ref offset); // schema
            SkipLengthEncodedString(data, ref offset); // table
            SkipLengthEncodedString(data, ref offset); // org_table

            // Column name
            string columnName = ReadLengthEncodedString(data, ref offset);
            _columnNames.Add(columnName);

            // Skip rest of column definition
            SkipLengthEncodedString(data, ref offset); // org_name
            offset += 1; // length of fixed fields
            offset += 2; // character set
            offset += 4; // column length
            offset += 1; // type
            offset += 2; // flags
            offset += 1; // decimals
            offset += 2; // filler
        }

        // EOF packet after column definitions
        if (data[offset] == 0xFE)
        {
            offset += 5; // Skip EOF packet
        }

        // Read rows
        while (offset < data.Length && data[offset] != 0xFE)
        {
            var row = new Dictionary<string, object?>();

            for (int i = 0; i < columnCount; i++)
            {
                if (data[offset] == 0xFB) // NULL
                {
                    row[_columnNames[i]] = null;
                    offset++;
                }
                else
                {
                    string value = ReadLengthEncodedString(data, ref offset);
                    row[_columnNames[i]] = value;
                }
            }

            _rows.Add(row);
        }
    }

    private long ReadLengthEncodedInteger(byte[] data, ref int offset)
    {
        byte first = data[offset++];
        if (first < 0xFB) return first;
        if (first == 0xFC) return BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(offset, 2));
        if (first == 0xFD) return BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(offset, 3));
        if (first == 0xFE) return BinaryPrimitives.ReadInt64LittleEndian(data.AsSpan(offset, 8));
        return 0;
    }

    private string ReadLengthEncodedString(byte[] data, ref int offset)
    {
        int length = (int)ReadLengthEncodedInteger(data, ref offset);
        if (length == 0) return "";
        string result = Encoding.UTF8.GetString(data, offset, length);
        offset += length;
        return result;
    }

    private void SkipLengthEncodedString(byte[] data, ref int offset)
    {
        int length = (int)ReadLengthEncodedInteger(data, ref offset);
        offset += length;
    }

    public bool Read()
    {
        _currentRow++;
        return _currentRow < _rows.Count;
    }

    public Task<bool> ReadAsync(CancellationToken ct = default)
    {
        return Task.FromResult(Read());
    }

    public int FieldCount => _columnNames.Count;

    public T GetValue<T>(int ordinal)
    {
        if (_currentRow < 0 || _currentRow >= _rows.Count)
            throw new InvalidOperationException("No current row");

        var row = _rows[_currentRow];
        var value = row[_columnNames[ordinal]];

        if (value == null) return default!;

        if (typeof(T) == typeof(string)) return (T)(object)value;
        if (typeof(T) == typeof(int)) return (T)(object)int.Parse((string)value);
        if (typeof(T) == typeof(long)) return (T)(object)long.Parse((string)value);
        if (typeof(T) == typeof(bool)) return (T)(object)(value.ToString() == "1");

        return (T)Convert.ChangeType(value, typeof(T));
    }

    public string GetName(int ordinal) => $"Column{ordinal}";

    public void Dispose() { }
    public ValueTask DisposeAsync() => ValueTask.CompletedTask;
}
