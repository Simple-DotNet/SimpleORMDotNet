using System.Buffers.Binary;
using System.Net.Sockets;
using System.Text;

namespace SimpleORMDotNet.Core.Protocol;

internal sealed class ProtocolWriter : IDisposable
{
    private readonly NetworkStream _stream;
    private readonly byte[] _buffer = new byte[1024];
    private int _position = 0;

    public ProtocolWriter(NetworkStream stream) => _stream = stream;

    public int Position
    {
        get => _position;
        set => _position = value;
    }

    public void WriteByte(byte value) => _buffer[_position++] = value;

    public void WriteInt32(int value)
    {
        BinaryPrimitives.WriteInt32BigEndian(_buffer.AsSpan(_position), value);
        _position += 4;
    }

    public void WriteInt16(short value)
    {
        BinaryPrimitives.WriteInt16BigEndian(_buffer.AsSpan(_position), value);
        _position += 2;
    }

    public void WriteString(string value)
    {
        if (string.IsNullOrEmpty(value))
        {
            _buffer[_position++] = 0;
            return;
        }
        int bytesWritten = Encoding.UTF8.GetBytes(value, _buffer.AsSpan(_position));
        _position += bytesWritten;
        _buffer[_position++] = 0; 
    }

    public void WriteObject(object? value)
    {
        switch (value)
        {
            case null:
                WriteInt32(-1);
                break;
            case int i:
                WriteInt32(4);
                WriteInt32(i);
                break;
            case string s:
                byte[] bytes = Encoding.UTF8.GetBytes(s);
                WriteInt32(bytes.Length);
                foreach (byte b in bytes) _buffer[_position++] = b;
                break;
            default:
                throw new NotSupportedException($"Type {value.GetType()} is not supported for parameters.");
        }
    }

    public async Task FlushAsync(CancellationToken ct)
    {
        await _stream.WriteAsync(_buffer.AsMemory(0, _position), ct);
        _position = 0;
    }

    public void Dispose() { }
}