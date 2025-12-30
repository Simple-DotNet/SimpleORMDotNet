using System.Buffers.Binary;
using System.Text;

namespace SimpleORMDotNet.Core.Protocol;

/// <summary>
/// Cassandra CQL Binary Protocol implementation.
/// Supports native protocol v4.
/// </summary>
internal static class CassandraProtocol
{
    public const byte ProtocolVersion = 0x04;

    // Frame header opcodes
    public const byte OP_ERROR = 0x00;
    public const byte OP_STARTUP = 0x01;
    public const byte OP_READY = 0x02;
    public const byte OP_AUTHENTICATE = 0x03;
    public const byte OP_OPTIONS = 0x05;
    public const byte OP_SUPPORTED = 0x06;
    public const byte OP_QUERY = 0x07;
    public const byte OP_RESULT = 0x08;
    public const byte OP_PREPARE = 0x09;
    public const byte OP_EXECUTE = 0x0A;

    public static byte[] CreateStartupFrame()
    {
        using var ms = new MemoryStream();

        // Write frame header
        ms.WriteByte(ProtocolVersion); // version
        ms.WriteByte(0x00); // flags
        ms.WriteByte(0x00); // stream (low byte)
        ms.WriteByte(0x00); // stream (high byte)
        ms.WriteByte(OP_STARTUP); // opcode

        // Body - string map with CQL_VERSION
        var body = new MemoryStream();
        WriteShort(body, 1); // map size
        WriteString(body, "CQL_VERSION");
        WriteString(body, "3.0.0");

        byte[] bodyBytes = body.ToArray();
        WriteInt(ms, bodyBytes.Length);
        ms.Write(bodyBytes);

        return ms.ToArray();
    }

    public static byte[] CreateQueryFrame(string cql)
    {
        using var ms = new MemoryStream();

        // Frame header
        ms.WriteByte(ProtocolVersion);
        ms.WriteByte(0x00);
        ms.WriteByte(0x00);
        ms.WriteByte(0x00);
        ms.WriteByte(OP_QUERY);

        // Body
        var body = new MemoryStream();
        WriteLongString(body, cql);
        WriteShort(body, 0x0000); // consistency level ONE
        WriteInt(body, 0x00); // query flags

        byte[] bodyBytes = body.ToArray();
        WriteInt(ms, bodyBytes.Length);
        ms.Write(bodyBytes);

        return ms.ToArray();
    }

    private static void WriteShort(Stream stream, int value)
    {
        byte[] bytes = new byte[2];
        BinaryPrimitives.WriteInt16BigEndian(bytes, (short)value);
        stream.Write(bytes);
    }

    private static void WriteInt(Stream stream, int value)
    {
        byte[] bytes = new byte[4];
        BinaryPrimitives.WriteInt32BigEndian(bytes, value);
        stream.Write(bytes);
    }

    private static void WriteString(Stream stream, string value)
    {
        byte[] bytes = Encoding.UTF8.GetBytes(value);
        WriteShort(stream, bytes.Length);
        stream.Write(bytes);
    }

    private static void WriteLongString(Stream stream, string value)
    {
        byte[] bytes = Encoding.UTF8.GetBytes(value);
        WriteInt(stream, bytes.Length);
        stream.Write(bytes);
    }
}
