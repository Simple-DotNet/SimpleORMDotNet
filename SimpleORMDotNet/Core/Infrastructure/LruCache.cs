using System.Collections.Generic;

namespace SimpleORMDotNet.Core.Infrastructure;

/// <summary>
/// A simple thread-safe LRU cache with fixed capacity.
/// </summary>
internal sealed class LruCache<TKey, TValue> where TKey : notnull
{
    private readonly int _capacity;
    private readonly Dictionary<TKey, LinkedListNode<CacheItem>> _dict;
    private readonly LinkedList<CacheItem> _list;
    private readonly object _lock = new();

    public LruCache(int capacity)
    {
        _capacity = capacity;
        _dict = new Dictionary<TKey, LinkedListNode<CacheItem>>(capacity);
        _list = new LinkedList<CacheItem>();
    }

    public bool TryGet(TKey key, out TValue? value)
    {
        lock (_lock)
        {
            if (_dict.TryGetValue(key, out var node))
            {
                // Move to front (most recently used)
                _list.Remove(node);
                _list.AddFirst(node);
                value = node.Value.Value;
                return true;
            }
            value = default;
            return false;
        }
    }

    public void Add(TKey key, TValue value)
    {
        lock (_lock)
        {
            if (_dict.TryGetValue(key, out var existingNode))
            {
                // Update value and move to front
                existingNode.Value.Value = value;
                _list.Remove(existingNode);
                _list.AddFirst(existingNode);
                return;
            }

            if (_dict.Count >= _capacity)
            {
                // Remove least recently used
                var last = _list.Last;
                if (last != null)
                {
                    _dict.Remove(last.Value.Key);
                    _list.RemoveLast();
                }
            }

            var newNode = new LinkedListNode<CacheItem>(new CacheItem(key, value));
            _list.AddFirst(newNode);
            _dict.Add(key, newNode);
        }
    }

    public bool Remove(TKey key)
    {
        lock (_lock)
        {
            if (_dict.TryGetValue(key, out var node))
            {
                _list.Remove(node);
                _dict.Remove(key);
                return true;
            }
            return false;
        }
    }

    public void Clear()
    {
        lock (_lock)
        {
            _dict.Clear();
            _list.Clear();
        }
    }

    public int Count
    {
        get
        {
            lock (_lock) return _dict.Count;
        }
    }

    private sealed class CacheItem
    {
        public TKey Key { get; }
        public TValue Value { get; set; }

        public CacheItem(TKey key, TValue value)
        {
            Key = key;
            Value = value;
        }
    }
}