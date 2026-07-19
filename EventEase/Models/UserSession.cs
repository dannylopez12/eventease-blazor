namespace EventEase.Models;

/// <summary>Sesión activa del usuario, persistida para dar continuidad entre recargas.</summary>
public record UserSession(
    string Nombre,
    string Email,
    DateTimeOffset StartedAt,
    DateTimeOffset LastActivity);
