using System;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace SimpleORMDotNet.Core.Protocol;

/// <summary>
/// Redis RESP (REdis Serialization Protocol) implementation.
/// Supports RESP2 protocol for command encoding and response parsing.
/// Zero external dependencies.
/// </summary>
internal static class RedisProtocol
{
    private const byte SIMPLE_STRING = (byte)'+';
    private const byte ERROR = (byte)'-';
    private const byte INTEGER = (byte)':';
    private const byte BULK_STRING = (byte)'$';
    private const byte ARRAY = (byte)'*';
    private static readonly byte[] CRLF = Encoding.UTF8.GetBytes("\r\n");

    /// <summary>
    /// Encodes a Redis command as a RESP array.
    /// Example: SET key value => *3\r\n$3\r\nSET\r\n$3\r\nkey\r\n$5\r\nvalue\r\n
    /// </summary>
    public static byte[] EncodeCommand(params string[] args)
    {
        using var ms = new MemoryStream();

        // Array header: *{count}\r\n
        ms.WriteByte(ARRAY);
        var countBytes = Encoding.UTF8.GetBytes(args.Length.ToString());
        ms.Write(countBytes, 0, countBytes.Length);
        ms.Write(CRLF, 0, CRLF.Length);

        // Each argument as bulk string: ${length}\r\n{data}\r\n
        foreach (var arg in args)
        {
            ms.WriteByte(BULK_STRING);
            var argBytes = Encoding.UTF8.GetBytes(arg);
            var lengthBytes = Encoding.UTF8.GetBytes(argBytes.Length.ToString());
            ms.Write(lengthBytes, 0, lengthBytes.Length);
            ms.Write(CRLF, 0, CRLF.Length);
            ms.Write(argBytes, 0, argBytes.Length);
            ms.Write(CRLF, 0, CRLF.Length);
        }

        return ms.ToArray();
    }

    /// <summary>
    /// Reads a RESP response from the stream.
    /// Returns parsed response as object (string, long, byte[], array, or null).
    /// </summary>
    public static async Task<object?> ReadResponseAsync(Stream stream, CancellationToken ct)
    {
        int typeByte = stream.ReadByte();
        if (typeByte == -1)
        {
            throw new IOException("Connection closed");
        }

        return (byte)typeByte switch
        {
            SIMPLE_STRING => await ReadSimpleStringAsync(stream, ct),
            ERROR => throw new InvalidOperationException(await ReadSimpleStringAsync(stream, ct)),
            INTEGER => await ReadIntegerAsync(stream, ct),
            BULK_STRING => await ReadBulkStringAsync(stream, ct),
            ARRAY => await ReadArrayAsync(stream, ct),
            _ => throw new InvalidOperationException($"Unknown RESP type: {(char)typeByte}")
        };
    }

    private static async Task<string> ReadSimpleStringAsync(Stream stream, CancellationToken ct)
    {
        return await ReadLineAsync(stream, ct);
    }

    private static async Task<long> ReadIntegerAsync(Stream stream, CancellationToken ct)
    {
        var line = await ReadLineAsync(stream, ct);
        return long.Parse(line);
    }

    private static async Task<byte[]?> ReadBulkStringAsync(Stream stream, CancellationToken ct)
    {
        var lengthStr = await ReadLineAsync(stream, ct);
        var length = int.Parse(lengthStr);

        if (length == -1)
        {
            return null; // Null bulk string
        }

        var buffer = new byte[length];
        int totalRead = 0;

        while (totalRead < length)
        {
            int read = await stream.ReadAsync(buffer.AsMemory(totalRead, length - totalRead), ct);
            if (read == 0)
            {
                throw new IOException("Connection closed while reading bulk string");
            }
            totalRead += read;
        }

        // Read trailing CRLF
        await ReadLineAsync(stream, ct);

        return buffer;
    }

    private static async Task<object?[]> ReadArrayAsync(Stream stream, CancellationToken ct)
    {
        var countStr = await ReadLineAsync(stream, ct);
        var count = int.Parse(countStr);

        if (count == -1)
        {
            return null!; // Null array
        }

        var array = new object?[count];
        for (int i = 0; i < count; i++)
        {
            array[i] = await ReadResponseAsync(stream, ct);
        }

        return array;
    }

    private static async Task<string> ReadLineAsync(Stream stream, CancellationToken ct)
    {
        var sb = new StringBuilder();

        while (true)
        {
            int b = stream.ReadByte();
            if (b == -1)
            {
                throw new IOException("Connection closed while reading line");
            }

            if (b == '\r')
            {
                int next = stream.ReadByte();
                if (next == '\n')
                {
                    break;
                }
                throw new InvalidOperationException("Expected \\n after \\r");
            }

            sb.Append((char)b);
        }

        await Task.CompletedTask;
        return sb.ToString();
    }

    /// <summary>
    /// Converts RESP bulk string response to UTF-8 string.
    /// </summary>
    public static string? BulkStringToString(byte[]? bulk)
    {
        return bulk != null ? Encoding.UTF8.GetString(bulk) : null;
    }

    /// <summary>
    /// Converts array of bulk strings to string array.
    /// </summary>
    public static string?[] ArrayToStrings(object?[] array)
    {
        var result = new string?[array.Length];
        for (int i = 0; i < array.Length; i++)
        {
            if (array[i] is byte[] bulk)
            {
                result[i] = BulkStringToString(bulk);
            }
        }
        return result;
    }
}
