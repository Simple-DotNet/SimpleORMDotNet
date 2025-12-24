using System.Net.Sockets;
using System.Text;
using System.Diagnostics;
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

    public bool IsConnected => (_socket != null && _socket.Connected) || _sqliteVfs != null;
    public string DatabaseName => _databaseName;
    public string ServerVersion => _dbType switch { 1 => "PostgreSQL", 0 => "SQLite", _ => "Unknown" };

    private RawDatabaseConnection(Socket socket, int dbType, string databaseName)
    {
        _socket = socket;
        _stream = new NetworkStream(_socket);
        _dbType = dbType;
        _databaseName = databaseName;
    }

    private RawDatabaseConnection(SqliteVfsEngine sqliteVfs, int dbType, string databaseName)
    {
        _sqliteVfs = sqliteVfs;
        _dbType = dbType;
        _databaseName = databaseName;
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

    public async Task ExecuteNonQueryAsync(string sql, object?[] parameters, CancellationToken ct)
    {
        var stopwatch = Stopwatch.StartNew();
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
            }
            else if (_dbType == 0 && _sqliteVfs != null)
            {
                byte[] rawData = Encoding.UTF8.GetBytes(sql);
                await _sqliteVfs.ExecuteWriteAsync(rawData, ct);
            }
            DatabaseEvents.OnQueryExecuted(sql, parameters, stopwatch.Elapsed);
        }
        catch (Exception ex)
        {
            DatabaseEvents.OnQueryExecuted(sql, parameters, stopwatch.Elapsed, ex);
            throw;
        }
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