namespace EventEase.Services;

/// <summary>
/// Abstracción sobre localStorage. Permite probar los servicios de estado
/// sin depender del runtime de JavaScript.
/// </summary>
public interface IBrowserStorage
{
    ValueTask<string?> GetAsync(string key);
    ValueTask SetAsync(string key, string value);
    ValueTask RemoveAsync(string key);
}
