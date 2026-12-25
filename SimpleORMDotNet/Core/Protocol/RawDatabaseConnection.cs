using System.Net.Sockets;
using System.Text;
using System.Diagnostics;
using System.Buffers.Binary;
using System.Security.Cryptography;
using SimpleORMDotNet.Core.Infrastructure;
using SimpleORMDotNet.Core.Events;

namespace SimpleORMDotNet.Core.Protocol;

internal sealed class RawDatabaseConnection : IAsyncDisposable
{
    private readonly Socket? _socket;
    private readonly NetworkStream? _stream;
    private readonly SqliteVfsEngine? _sqliteVfs;
    private readonly int _dbType; // 0 = Sqlite, 1 = Postgres
    private readonly string _databaseName;
    private byte _mySqlSequence;

    public bool IsConnected => (_socket != null && _socket.Connected) || _sqliteVfs != null;
    public string DatabaseName => _databaseName;
    public string ServerVersion => _dbType switch { 1 => "PostgreSQL", 0 => "SQLite", 7 => "MySQL", 3 => "Cassandra", _ => "Unknown" };

    private RawDatabaseConnection(Socket socket, int dbType, string databaseName)
    {
        _socket = socket;
        _stream = new NetworkStream(_socket);
        _dbType = dbType;
        _databaseName = databaseName;
        _mySqlSequence = 0;
    }

    private RawDatabaseConnection(SqliteVfsEngine sqliteVfs, int dbType, string databaseName)
    {
        _sqliteVfs = sqliteVfs;
        _dbType = dbType;
        _databaseName = databaseName;
        _mySqlSequence = 0;
    }

    public static async Task<RawDatabaseConnection> OpenAsync(ConnectionSettings settings, int dbType, CancellationToken ct)
    {
        DatabaseEvents.OnConnectionOpening();
        if (dbType == 0) // SQLite
        {
            DatabaseEvents.OnLog(LogLevel.Debug, $"SQLite: Opening database file {settings.Database}");
            var vfs = new SqliteVfsEngine(settings.Database);
            var connection = new RawDatabaseConnection(vfs, dbType, settings.Database);
            DatabaseEvents.OnConnectionOpened(TimeSpan.Zero);
            return connection;
        }

        DatabaseEvents.OnLog(LogLevel.Debug, $"Network: Connecting to {settings.Host}:{settings.Port} (Type: {dbType})");
        var socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
        var stopwatch = Stopwatch.StartNew();
        try
        {
            await socket.ConnectAsync(settings.Host, settings.Port, ct);
            var connection = new RawDatabaseConnection(socket, dbType, settings.Database);
            
            if (dbType == 1) // Postgres handshake
            {
                await connection.PostgresHandshakeAsync(settings, ct);
            }
            else if (dbType == 7) // MySQL handshake
            {
                await connection.MySqlHandshakeAsync(settings, ct);
            }
            else if (dbType == 3) // Cassandra handshake
            {
                await connection.CassandraHandshakeAsync(settings, ct);
            }

            DatabaseEvents.OnConnectionOpened(stopwatch.Elapsed);
            return connection;
        }
        catch (Exception ex)
        {
            DatabaseEvents.OnConnectionError(ex);
            socket.Dispose();
            throw;
        }
    }

    private async Task PostgresHandshakeAsync(ConnectionSettings settings, CancellationToken ct)
    {
        if (_stream == null) return;
        DatabaseEvents.OnLog(LogLevel.Debug, "Starting PostgreSQL handshake...");
        var writer = new ProtocolWriter(_stream);
        var reader = new ProtocolReader(_stream);

        // StartupMessage
        writer.WriteInt32(0); // Length placeholder
        writer.WriteInt32(196608); // Protocol version 3.0
        writer.WriteString("user"); writer.WriteString(settings.User);
        writer.WriteString("database"); writer.WriteString(settings.Database);
        writer.WriteByte(0);
        
        int length = writer.Position;
        writer.Position = 0;
        writer.WriteInt32(length);
        await writer.FlushAsync(ct);

        // Simple auth handling
        int iteration = 0;
        const int maxIterations = 100;
        while (true)
        {
            iteration++;
            if (iteration > maxIterations)
            {
                DatabaseEvents.OnLog(LogLevel.Error, "PostgreSQL handshake exceeded maximum iterations, possible protocol mismatch.");
                throw new InvalidOperationException("PostgreSQL handshake failed: too many iterations.");
            }

            byte type = await reader.ReadByteAsync(ct);
            int len = await reader.ReadInt32Async(ct);

            if (type == 'R') // Authentication request
            {
                int authType = await reader.ReadInt32Async(ct);
                if (authType == 0)
                {
                    DatabaseEvents.OnLog(LogLevel.Debug, "PostgreSQL authentication successful.");
                    break; // AuthOK
                }
                if (authType == 3) // CleartextPassword
                {
                    DatabaseEvents.OnLog(LogLevel.Debug, "PostgreSQL requesting cleartext password...");
                    writer.WriteByte((byte)'p');
                    writer.WriteInt32(4 + settings.Password.Length + 1);
                    writer.WriteString(settings.Password);
                    await writer.FlushAsync(ct);
                }
            }
            else if (type == 'Z') break; // ReadyForQuery
            else if (type == 'E')
            {
                DatabaseEvents.OnLog(LogLevel.Error, "PostgreSQL handshake failed: Database error.");
                throw new Exception("Database error during handshake");
            }
            else // Skip other messages
            {
                for (int i = 0; i < len - 4; i++) await reader.ReadByteAsync(ct);
            }
        }
    }

    private async Task MySqlHandshakeAsync(ConnectionSettings settings, CancellationToken ct)
    {
        if (_stream == null) return;
        DatabaseEvents.OnLog(LogLevel.Debug, "Starting MySQL handshake...");

        // Local helper to read a MySQL packet
        async Task<(byte[] payload, byte sequence)> ReadMySqlPacketAsync()
        {
            byte[] header = new byte[4];
            await _stream.ReadExactlyAsync(header, ct);
            int length = header[0] | (header[1] << 8) | (header[2] << 16);
            byte sequence = header[3];
            byte[] payload = new byte[length];
            await _stream.ReadExactlyAsync(payload, ct);
            return (payload, sequence);
        }

        // Local helper to write a MySQL packet
        async Task WriteMySqlPacketAsync(byte[] payload, byte sequence)
        {
            int length = payload.Length;
            byte[] header = new byte[4];
            header[0] = (byte)(length & 0xFF);
            header[1] = (byte)((length >> 8) & 0xFF);
            header[2] = (byte)((length >> 16) & 0xFF);
            header[3] = sequence;
            await _stream.WriteAsync(header, ct);
            await _stream.WriteAsync(payload, ct);
        }

        // Compute mysql_native_password hash
        byte[] ComputeMySQLNativePasswordHash(string password, byte[] scramble)
        {
            if (string.IsNullOrEmpty(password)) return Array.Empty<byte>();

            using SHA1 sha1 = SHA1.Create();
            byte[] passwordHash = sha1.ComputeHash(Encoding.UTF8.GetBytes(password));
            byte[] passwordHashHash = sha1.ComputeHash(passwordHash);
            byte[] combined = new byte[scramble.Length + passwordHashHash.Length];
            scramble.CopyTo(combined, 0);
            passwordHashHash.CopyTo(combined, scramble.Length);
            byte[] scrambleHash = sha1.ComputeHash(combined);
            byte[] result = new byte[passwordHash.Length];
            for (int i = 0; i < result.Length; i++)
                result[i] = (byte)(passwordHash[i] ^ scrambleHash[i]);
            return result;
        }

        // Read initial handshake packet
        var (handshakePayload, seq) = await ReadMySqlPacketAsync();
        int offset = 0;
        byte protocolVersion = handshakePayload[offset++];
        if (protocolVersion != 10)
        {
            DatabaseEvents.OnLog(LogLevel.Error, $"Unsupported MySQL protocol version {protocolVersion}. Only version 10 (4.1+) is supported.");
            throw new NotSupportedException($"MySQL protocol version {protocolVersion} not supported.");
        }

        // Skip server version null-terminated string
        int versionEnd = Array.IndexOf(handshakePayload, (byte)0, offset);
        string serverVersion = Encoding.UTF8.GetString(handshakePayload, offset, versionEnd - offset);
        offset = versionEnd + 1;

        // Skip connection id (4 bytes)
        offset += 4;

        // Read auth‑plugin‑data (first 8 bytes of scramble)
        byte[] scramble1 = handshakePayload.Skip(offset).Take(8).ToArray();
        offset += 8;

        // Skip filler byte
        offset += 1;

        // Read capability flags (lower 2 bytes) and skip other fields
        // For simplicity we assume CLIENT_PROTOCOL_41 and CLIENT_SECURE_CONNECTION are set
        offset += 10; // skip capability flags (2 bytes), character set (1), status flags (2), capability flags upper (2), auth plugin data length (1), reserved (10)

        // Read rest of scramble (if CLIENT_SECURE_CONNECTION)
        byte[] scramble2 = Array.Empty<byte>();
        if (handshakePayload.Length > offset && handshakePayload[offset] != 0)
        {
            scramble2 = handshakePayload.Skip(offset).TakeWhile(b => b != 0).ToArray();
            offset += scramble2.Length + 1; // null terminator
        }

        byte[] fullScramble = scramble1.Concat(scramble2).ToArray();

        // Build handshake response packet
        using var ms = new MemoryStream();
        // Capability flags: CLIENT_PROTOCOL_41 | CLIENT_SECURE_CONNECTION | CLIENT_PLUGIN_AUTH
        uint clientFlags = 0x00000200 | 0x00010000 | 0x00080000;
        ms.Write(BitConverter.GetBytes(clientFlags), 0, 4);
        // Max packet size (default 16MB)
        ms.Write(BitConverter.GetBytes(0x400000), 0, 4);
        // Character set (utf8_general_ci = 33)
        ms.WriteByte(33);
        // Filler (23 bytes)
        ms.Write(new byte[23], 0, 23);
        // Username
        ms.Write(Encoding.UTF8.GetBytes(settings.User));
        ms.WriteByte(0);
        // Password hash
        byte[] passwordHash = ComputeMySQLNativePasswordHash(settings.Password, fullScramble);
        ms.WriteByte((byte)passwordHash.Length);
        ms.Write(passwordHash, 0, passwordHash.Length);
        // Database (optional)
        if (!string.IsNullOrEmpty(settings.Database))
        {
            ms.Write(Encoding.UTF8.GetBytes(settings.Database));
            ms.WriteByte(0);
        }
        // Auth plugin name
        ms.Write(Encoding.UTF8.GetBytes("mysql_native_password"));
        ms.WriteByte(0);

        await WriteMySqlPacketAsync(ms.ToArray(), (byte)(seq + 1));

        // Read server response
        var (responsePayload, _) = await ReadMySqlPacketAsync();
        if (responsePayload.Length == 0 || responsePayload[0] == 0xFE)
        {
            DatabaseEvents.OnLog(LogLevel.Error, "MySQL server requested old password authentication, which is not supported.");
            throw new NotSupportedException("Old password authentication not supported.");
        }
        if (responsePayload[0] == 0x00) // OK packet
        {
            DatabaseEvents.OnLog(LogLevel.Debug, "MySQL authentication successful.");
            return;
        }
        if (responsePayload[0] == 0xFF) // ERR packet
        {
            // Error packet: FF [error code] [SQL state marker #] [SQL state] [message]
            ushort errorCode = BinaryPrimitives.ReadUInt16LittleEndian(responsePayload.AsSpan(1));
            string errorMsg = Encoding.UTF8.GetString(responsePayload, 5, responsePayload.Length - 5);
            DatabaseEvents.OnLog(LogLevel.Error, $"MySQL authentication failed: {errorCode} {errorMsg}");
            throw new Exception($"MySQL authentication failed: {errorMsg}");
        }

        DatabaseEvents.OnLog(LogLevel.Error, "Unexpected MySQL handshake response.");
        throw new InvalidOperationException("Unexpected MySQL handshake response.");
    }

    private async Task CassandraHandshakeAsync(ConnectionSettings settings, CancellationToken ct)
    {
        if (_stream == null) return;
        DatabaseEvents.OnLog(LogLevel.Debug, "Starting Cassandra handshake...");
        // TODO: Implement Cassandra binary protocol handshake
        // For now, we assume handshake succeeds (no authentication)
        DatabaseEvents.OnLog(LogLevel.Debug, "Cassandra handshake skipped (not implemented).");
    }

    // MySQL packet helpers
    private async Task<(byte[] payload, byte sequence)> ReadMySqlPacketAsync(CancellationToken ct)
    {
        if (_stream == null) throw new InvalidOperationException("No network stream.");
        byte[] header = new byte[4];
        await _stream.ReadExactlyAsync(header, ct);
        int length = header[0] | (header[1] << 8) | (header[2] << 16);
        byte sequence = header[3];
        byte[] payload = new byte[length];
        await _stream.ReadExactlyAsync(payload, ct);
        return (payload, sequence);
    }

    private async Task WriteMySqlPacketAsync(byte[] payload, byte sequence, CancellationToken ct)
    {
        if (_stream == null) throw new InvalidOperationException("No network stream.");
        int length = payload.Length;
        byte[] header = new byte[4];
        header[0] = (byte)(length & 0xFF);
        header[1] = (byte)((length >> 8) & 0xFF);
        header[2] = (byte)((length >> 16) & 0xFF);
        header[3] = sequence;
        await _stream.WriteAsync(header, ct);
        await _stream.WriteAsync(payload, ct);
    }

    private byte NextMySqlSequence()
    {
        byte seq = _mySqlSequence;
        _mySqlSequence = (byte)((_mySqlSequence + 1) % 256);
        return seq;
    }

    public async Task<int> ExecuteNonQueryAsync(string sql, object?[] parameters, CancellationToken ct)
    {
        var stopwatch = Stopwatch.StartNew();
        int rowsAffected = 0;
        try
        {
            if (_dbType == 1 && _stream != null)
            {
                using ProtocolWriter writer = new ProtocolWriter(_stream);
                if (parameters.Length == 0)
                {
                    DatabaseEvents.OnLog(LogLevel.Debug, "PostgreSQL: Sending simple query.");
                    writer.WriteByte((byte)'Q');
                    writer.WriteString(sql);
                }
                else
                {
                    DatabaseEvents.OnLog(LogLevel.Debug, $"PostgreSQL: Sending extended query with {parameters.Length} parameters.");
                    // Extended query protocol
                    writer.WriteByte((byte)'P');
                    writer.WriteInt32(0); // Length placeholder
                    int start = writer.Position - 4;
                    writer.WriteString(""); // statement name
                    writer.WriteString(sql);
                    writer.WriteInt16(0); // parameter types
                    int end = writer.Position;
                    writer.Position = start;
                    writer.WriteInt32(end - start);
                    writer.Position = end;

                    writer.WriteByte((byte)'B');
                    writer.WriteInt32(0); // Length placeholder
                    start = writer.Position - 4;
                    writer.WriteString(""); // portal
                    writer.WriteString(""); // statement
                    writer.WriteInt16(0); // formats
                    writer.WriteInt16((short)parameters.Length);
                    foreach (object? p in parameters) writer.WriteObject(p);
                    writer.WriteInt16(0); // result formats
                    end = writer.Position;
                    writer.Position = start;
                    writer.WriteInt32(end - start);
                    writer.Position = end;

                    writer.WriteByte((byte)'E');
                    writer.WriteInt32(9);
                    writer.WriteString("");
                    writer.WriteInt32(0);

                    writer.WriteByte((byte)'S');
                    writer.WriteInt32(4);
                }
                await writer.FlushAsync(ct);
                // For now, return 1 to indicate success. Full protocol parsing for affected rows will be added later.
                rowsAffected = 1;
            }
            else if (_dbType == 0 && _sqliteVfs != null)
            {
                byte[] rawData = Encoding.UTF8.GetBytes(sql);
                await _sqliteVfs.ExecuteWriteAsync(rawData, ct);
                // SQLite: Return 1 to indicate success. Full affected rows support will be added later.
                rowsAffected = 1;
            }
            else if (_dbType == 3 && _stream != null)
            {
                // Cassandra CQL query (no parameters)
                if (parameters.Length > 0)
                    throw new NotImplementedException("Cassandra parameterized queries not yet supported.");
                DatabaseEvents.OnLog(LogLevel.Debug, "Cassandra raw query execution not implemented.");
                throw new NotImplementedException("Cassandra raw query execution not yet implemented.");
            }
            else if (_dbType == 7 && _stream != null)
            {
                // MySQL simple query (no parameters)
                if (parameters.Length > 0)
                    throw new NotImplementedException("MySQL parameterized queries not yet supported.");

                byte sequence = NextMySqlSequence();
                // COM_QUERY = 0x03
                byte[] queryBytes = Encoding.UTF8.GetBytes(sql);
                byte[] payload = new byte[1 + queryBytes.Length];
                payload[0] = 0x03; // COM_QUERY
                Buffer.BlockCopy(queryBytes, 0, payload, 1, queryBytes.Length);
                await WriteMySqlPacketAsync(payload, sequence, ct);

                // Read response
                var (responsePayload, _) = await ReadMySqlPacketAsync(ct);
                if (responsePayload.Length == 0)
                    throw new InvalidOperationException("Empty response from MySQL.");
                byte responseType = responsePayload[0];
                if (responseType == 0x00) // OK packet
                {
                    // Parse affected rows from OK packet (lenenc-int at position 1)
                    int pos = 1;
                    (rowsAffected, pos) = ReadLengthEncodedInt(responsePayload, pos);
                }
                else if (responseType == 0xFF) // ERR packet
                {
                    ushort errorCode = BinaryPrimitives.ReadUInt16LittleEndian(responsePayload.AsSpan(1));
                    string errorMsg = Encoding.UTF8.GetString(responsePayload, 5, responsePayload.Length - 5);
                    throw new Exception($"MySQL error {errorCode}: {errorMsg}");
                }
                else
                {
                    // Result set packet (not expected for non‑query)
                    // For simplicity, treat as success
                    rowsAffected = 1;
                }
            }
            DatabaseEvents.OnQueryExecuted(sql, parameters, stopwatch.Elapsed);
            return rowsAffected;
        }
        catch (Exception ex)
        {
            DatabaseEvents.OnQueryExecuted(sql, parameters, stopwatch.Elapsed, ex);
            throw;
        }
    }

    private static (int value, int newPos) ReadLengthEncodedInt(byte[] data, int pos)
    {
        byte first = data[pos];
        if (first < 0xFB)
        {
            return (first, pos + 1);
        }
        else if (first == 0xFC)
        {
            return (BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(pos + 1)), pos + 3);
        }
        else if (first == 0xFD)
        {
            return (data[pos + 1] | (data[pos + 2] << 8) | (data[pos + 3] << 16), pos + 4);
        }
        else if (first == 0xFE)
        {
            return ((int)BinaryPrimitives.ReadUInt64LittleEndian(data.AsSpan(pos + 1)), pos + 9);
        }
        return (0, pos);
    }

    public async Task<IDataReader> ExecuteReaderAsync(string sql, object?[] parameters, CancellationToken ct)
    {
        var stopwatch = Stopwatch.StartNew();
        try
        {
            if (_dbType == 1 && _stream != null)
            {
                using ProtocolWriter writer = new(_stream);
                writer.WriteByte((byte)'Q');
                writer.WriteString(sql);
                await writer.FlushAsync(ct);
                var reader = new PostgresDataReader(_stream);
                DatabaseEvents.OnQueryExecuted(sql, parameters, stopwatch.Elapsed);
                return reader;
            }
            else if (_dbType == 0 && _sqliteVfs != null)
            {
                var reader = new SqliteDataReader(_sqliteVfs);
                DatabaseEvents.OnQueryExecuted(sql, parameters, stopwatch.Elapsed);
                return reader;
            }
            else if (_dbType == 3 && _stream != null)
            {
                // Cassandra CQL query (no parameters)
                if (parameters.Length > 0)
                    throw new NotImplementedException("Cassandra parameterized queries not yet supported.");
                DatabaseEvents.OnLog(LogLevel.Debug, "Cassandra raw query execution not implemented.");
                throw new NotImplementedException("Cassandra raw query execution not yet implemented.");
            }
            else if (_dbType == 7 && _stream != null)
            {
                // MySQL simple query (no parameters)
                if (parameters.Length > 0)
                    throw new NotImplementedException("MySQL parameterized queries not yet supported.");
                // For now, throw not implemented for SELECT queries
                throw new NotImplementedException("MySQL SELECT queries not yet implemented in raw driver. Use optional provider.");
            }
            throw new NotImplementedException("Reader not implemented for this dialect yet.");
        }
        catch (Exception ex)
        {
            DatabaseEvents.OnQueryExecuted(sql, parameters, stopwatch.Elapsed, ex);
            throw;
        }
    }

    public async Task BeginTransactionAsync(CancellationToken ct)
    {
        await ExecuteNonQueryAsync("BEGIN;", [], ct);
    }

    public async Task CommitAsync(CancellationToken ct)
    {
        await ExecuteNonQueryAsync("COMMIT;", [], ct);
    }

    public async Task RollbackAsync(CancellationToken ct)
    {
        await ExecuteNonQueryAsync("ROLLBACK;", [], ct);
    }

    public async ValueTask DisposeAsync()
    {
        DatabaseEvents.OnConnectionClosing();
        if (_stream != null) await _stream.DisposeAsync();
        _socket?.Dispose();
        if (_sqliteVfs != null) await _sqliteVfs.DisposeAsync();
        DatabaseEvents.OnConnectionClosed();
    }
}