using System.Collections.Concurrent;
using EventEase.Services;

namespace EventEase.Tests;

/// <summary>localStorage en memoria: permite probar la persistencia sin navegador.</summary>
public sealed class FakeStorage : IBrowserStorage
{
    private readonly ConcurrentDictionary<string, string> _items = new();

    public int Writes { get; private set; }

    public ValueTask<string?> GetAsync(string key) =>
        ValueTask.FromResult(_items.TryGetValue(key, out var v) ? v : null);

    public ValueTask SetAsync(string key, string value)
    {
        _items[key] = value;
        Writes++;
        return ValueTask.CompletedTask;
    }

    public ValueTask RemoveAsync(string key)
    {
        _items.TryRemove(key, out _);
        return ValueTask.CompletedTask;
    }

    public bool Contains(string key) => _items.ContainsKey(key);
}

/// <summary>Reloj controlable para probar la caducidad de sesión sin esperar.</summary>
public sealed class FakeClock(DateTimeOffset start) : TimeProvider
{
    private DateTimeOffset _now = start;

    public override DateTimeOffset GetUtcNow() => _now;

    public void Advance(TimeSpan by) => _now = _now.Add(by);
}
