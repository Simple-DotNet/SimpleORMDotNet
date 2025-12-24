using System.Buffers.Binary;
using System.Net.Sockets;
using System.Text;

namespace SimpleORMDotNet.Core.Protocol;

internal sealed class ProtocolReader
{
    private readonly NetworkStream _stream;
    private readonly byte[] _buffer = new byte[8192];

    public ProtocolReader(NetworkStream stream) => _stream = stream;

    public async Task<byte> ReadByteAsync(CancellationToken ct)
    {
        await _stream.ReadExactlyAsync(_buffer.AsMemory(0, 1), ct);
        return _buffer[0];
    }

    public async Task<int> ReadInt32Async(CancellationToken ct)
    {
        await _stream.ReadExactlyAsync(_buffer.AsMemory(0, 4), ct);
        return BinaryPrimitives.ReadInt32BigEndian(_buffer.AsSpan(0, 4));
    }

    public async Task<short> ReadInt16Async(CancellationToken ct)
    {
        await _stream.ReadExactlyAsync(_buffer.AsMemory(0, 2), ct);
        return BinaryPrimitives.ReadInt16BigEndian(_buffer.AsSpan(0, 2));
    }

    public async Task<string> ReadStringAsync(int length, CancellationToken ct)
    {
        await _stream.ReadExactlyAsync(_buffer.AsMemory(0, length), ct);
        return Encoding.UTF8.GetString(_buffer, 0, length);
    }
}