using System.Buffers.Binary;
using System.Runtime.InteropServices;
using SimpleORMDotNet.Core.Events;

namespace SimpleORMDotNet.Core.Protocol;

internal sealed partial class SqliteVfsEngine(string ConnectionString) : IAsyncDisposable, IDisposable
{
    private const int PageSize = 4096;
    private readonly FileStream _fileStream = new(ConnectionString, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.ReadWrite, PageSize, true);

    public async Task<byte[]> ReadPageAsync(int pageNumber, CancellationToken ct)
    {
        DatabaseEvents.OnLog(LogLevel.Debug, $"SQLite: Reading page {pageNumber} from {ConnectionString}");
        byte[] buffer = new byte[PageSize];
        // SQLite pages are 1-indexed. Page 1 starts at offset 0.
        long offset = (long)(pageNumber - 1) * PageSize;
        
        _fileStream.Seek(offset, SeekOrigin.Begin);
        await _fileStream.ReadExactlyAsync(buffer.AsMemory(0, PageSize), ct);
        return buffer;
    }

    public int GetCellCount(byte[] pageBuffer)
    {
        // For a Table B-Tree Leaf Page, the cell count is at offset 3
        // (Offset 100 for Page 1, but usually we look at Page 2+)
        return BinaryPrimitives.ReadInt16BigEndian(pageBuffer.AsSpan(3, 2));
    }

    public async Task ExecuteWriteAsync(byte[] data, CancellationToken ct)
    {
        DatabaseEvents.OnLog(LogLevel.Debug, $"SQLite: Writing {data.Length} bytes to {ConnectionString}");
        await _fileStream.WriteAsync(data.AsMemory(), ct);
    }

    public void Dispose()
    {
        _fileStream.Dispose();
    }

    public async ValueTask DisposeAsync()
    {
        await _fileStream.DisposeAsync();
    }
}