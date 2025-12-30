using System.Buffers.Binary;
using System.Text;

namespace SimpleORMDotNet.Core.Protocol;

/// <summary>
/// MongoDB Wire Protocol implementation.
/// Supports OP_MSG format (MongoDB 3.6+).
/// </summary>
internal static class MongoProtocol
{
    public const int OP_MSG = 2013;
    public const int OP_REPLY = 1;

    public static byte[] CreateCommandMessage(string database, string command)
    {
        using var ms = new MemoryStream();

        // Create BSON document for command
        var bson = CreateBsonDocument(new Dictionary<string, object>
        {
            { command, 1 },
            { "$db", database }
        });

        // Message header
        WriteInt32(ms, 0); // messageLength (will update)
        WriteInt32(ms, 1); // requestID
        WriteInt32(ms, 0); // responseTo
        WriteInt32(ms, OP_MSG); // opCode

        // OP_MSG flags (checksumPresent = false)
        WriteInt32(ms, 0);

        // Payload type 0 (single document)
        ms.WriteByte(0);
        ms.Write(bson);

        // Update message length
        byte[] message = ms.ToArray();
        BinaryPrimitives.WriteInt32LittleEndian(message.AsSpan(0, 4), message.Length);

        return message;
    }

    public static byte[] CreateInsertMessage(string database, string collection, Dictionary<string, object> document)
    {
        var command = new Dictionary<string, object>
        {
            { "insert", collection },
            { "documents", new[] { document } },
            { "$db", database }
        };

        return CreateCommandMessage(database, "insert");
    }

    private static byte[] CreateBsonDocument(Dictionary<string, object> doc)
    {
        using var ms = new MemoryStream();
        WriteInt32(ms, 0); // placeholder for size

        foreach (var kvp in doc)
        {
            WriteBsonElement(ms, kvp.Key, kvp.Value);
        }

        ms.WriteByte(0); // document terminator

        byte[] bson = ms.ToArray();
        BinaryPrimitives.WriteInt32LittleEndian(bson.AsSpan(0, 4), bson.Length);
        return bson;
    }

    private static void WriteBsonElement(Stream stream, string name, object value)
    {
        if (value is int intVal)
        {
            stream.WriteByte(0x10); // int32
            WriteCString(stream, name);
            WriteInt32(stream, intVal);
        }
        else if (value is string strVal)
        {
            stream.WriteByte(0x02); // string
            WriteCString(stream, name);
            byte[] bytes = Encoding.UTF8.GetBytes(strVal);
            WriteInt32(stream, bytes.Length + 1);
            stream.Write(bytes);
            stream.WriteByte(0);
        }
        else if (value is bool boolVal)
        {
            stream.WriteByte(0x08); // boolean
            WriteCString(stream, name);
            stream.WriteByte((byte)(boolVal ? 1 : 0));
        }
    }

    private static void WriteInt32(Stream stream, int value)
    {
        byte[] bytes = new byte[4];
        BinaryPrimitives.WriteInt32LittleEndian(bytes, value);
        stream.Write(bytes);
    }

    private static void WriteCString(Stream stream, string value)
    {
        byte[] bytes = Encoding.UTF8.GetBytes(value);
        stream.Write(bytes);
        stream.WriteByte(0);
    }
}
