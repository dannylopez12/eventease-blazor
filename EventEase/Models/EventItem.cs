namespace EventEase.Models;

/// <summary>Evento disponible para registro.</summary>
public record EventItem(string Id, string Nombre, DateOnly Fecha, string Lugar, int Cupo);
