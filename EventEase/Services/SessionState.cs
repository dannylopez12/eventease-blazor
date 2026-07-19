using System.Text.Json;
using EventEase.Models;

namespace EventEase.Services;

/// <summary>
/// Gestión de estado de la sesión del usuario. Mantiene la sesión en memoria,
/// la persiste en localStorage para dar continuidad entre recargas y la caduca
/// tras un periodo de inactividad.
/// </summary>
public sealed class SessionState(IBrowserStorage storage, TimeProvider clock)
{
    public const string StorageKey = "eventease.session";
    public static readonly TimeSpan IdleTimeout = TimeSpan.FromMinutes(30);

    /// <summary>Se dispara cuando la sesión cambia, para que la UI vuelva a renderizar.</summary>
    public event Action? OnChange;

    public UserSession? Current { get; private set; }
    public bool IsAuthenticated => Current is not null;

    /// <summary>Restaura la sesión guardada. Descarta las sesiones caducadas o corruptas.</summary>
    public async Task InitializeAsync()
    {
        var json = await storage.GetAsync(StorageKey);
        if (string.IsNullOrWhiteSpace(json)) return;

        UserSession? saved;
        try
        {
            saved = JsonSerializer.Deserialize<UserSession>(json);
        }
        catch (JsonException)
        {
            await storage.RemoveAsync(StorageKey);
            return;
        }

        if (saved is null || clock.GetUtcNow() - saved.LastActivity > IdleTimeout)
        {
            await storage.RemoveAsync(StorageKey);
            return;
        }

        Current = saved;
        NotifyChanged();
    }

    public async Task SignInAsync(string nombre, string email)
    {
        var now = clock.GetUtcNow();
        Current = new UserSession(nombre.Trim(), email.Trim().ToLowerInvariant(), now, now);
        await PersistAsync();
        NotifyChanged();
    }

    /// <summary>Renueva la marca de actividad para que la sesión no caduque mientras se usa la app.</summary>
    public async Task TouchAsync()
    {
        if (Current is null) return;
        Current = Current with { LastActivity = clock.GetUtcNow() };
        await PersistAsync();
    }

    public async Task SignOutAsync()
    {
        Current = null;
        await storage.RemoveAsync(StorageKey);
        NotifyChanged();
    }

    private ValueTask PersistAsync() =>
        storage.SetAsync(StorageKey, JsonSerializer.Serialize(Current));

    private void NotifyChanged() => OnChange?.Invoke();
}
