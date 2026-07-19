using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using EventEase.Models;

namespace EventEase.Services;

public record RegistrationResult(bool Success, string Message)
{
    public static RegistrationResult Ok(string message) => new(true, message);
    public static RegistrationResult Fail(string message) => new(false, message);
}

/// <summary>
/// Rastreador de asistencia: registra participantes, controla el cupo y
/// lleva el check-in / check-out de cada evento.
/// </summary>
public sealed class AttendanceService(IBrowserStorage storage, TimeProvider clock)
{
    public const string StorageKey = "eventease.attendance";

    private readonly List<AttendanceRecord> _records = [];

    public event Action? OnChange;

    public IReadOnlyList<EventItem> Events { get; } =
    [
        new("blz-101", "Taller de Blazor desde cero", new DateOnly(2026, 8, 12), "Sala Norte", 3),
        new("ai-dev", "IA aplicada al desarrollo", new DateOnly(2026, 8, 19), "Auditorio", 50),
        new("ux-lab", "Laboratorio de UX", new DateOnly(2026, 9, 2), "Sala Creativa", 25),
    ];

    public IReadOnlyList<AttendanceRecord> Records => _records;

    public EventItem? FindEvent(string eventoId) => Events.FirstOrDefault(e => e.Id == eventoId);

    public IReadOnlyList<AttendanceRecord> RecordsFor(string eventoId) =>
        [.. _records.Where(r => r.Attendee.EventoId == eventoId)];

    /// <summary>
    /// Valida y registra a un asistente. La validación se repite aquí (no solo en el
    /// formulario) para que el servicio sea confiable si se invoca desde otro lugar.
    /// </summary>
    public RegistrationResult Register(Attendee attendee)
    {
        var errors = new List<ValidationResult>();
        if (!Validator.TryValidateObject(attendee, new ValidationContext(attendee), errors, validateAllProperties: true))
            return RegistrationResult.Fail(errors[0].ErrorMessage ?? "Datos de registro inválidos.");

        var evento = FindEvent(attendee.EventoId);
        if (evento is null)
            return RegistrationResult.Fail("El evento seleccionado no existe.");

        var email = attendee.Email.Trim().ToLowerInvariant();
        if (_records.Any(r => r.Attendee.EventoId == evento.Id && r.Attendee.Email == email))
            return RegistrationResult.Fail($"El correo {email} ya está registrado en «{evento.Nombre}».");

        if (RecordsFor(evento.Id).Count >= evento.Cupo)
            return RegistrationResult.Fail($"«{evento.Nombre}» alcanzó su cupo de {evento.Cupo} asistentes.");

        attendee.Nombre = attendee.Nombre.Trim();
        attendee.Email = email;
        _records.Add(new AttendanceRecord { Attendee = attendee, RegisteredAt = clock.GetUtcNow() });
        NotifyChanged();
        return RegistrationResult.Ok($"{attendee.Nombre} quedó registrado en «{evento.Nombre}».");
    }

    /// <summary>Marca la entrada del asistente al evento.</summary>
    public bool CheckIn(string attendeeId)
    {
        var record = _records.FirstOrDefault(r => r.Attendee.Id == attendeeId);
        if (record is null || record.CheckedInAt is not null) return false;

        record.CheckedInAt = clock.GetUtcNow();
        NotifyChanged();
        return true;
    }

    /// <summary>Marca la salida del asistente. Solo aplica si ya hizo check-in.</summary>
    public bool CheckOut(string attendeeId)
    {
        var record = _records.FirstOrDefault(r => r.Attendee.Id == attendeeId);
        if (record is null || record.CheckedInAt is null || record.CheckedOutAt is not null) return false;

        record.CheckedOutAt = clock.GetUtcNow();
        NotifyChanged();
        return true;
    }

    public AttendanceStats StatsFor(string eventoId)
    {
        var records = RecordsFor(eventoId);
        return new AttendanceStats(
            Registrados: records.Count,
            Presentes: records.Count(r => r.IsPresent),
            Retirados: records.Count(r => r.CheckedOutAt is not null));
    }

    public async Task InitializeAsync()
    {
        var json = await storage.GetAsync(StorageKey);
        if (string.IsNullOrWhiteSpace(json)) return;

        try
        {
            var saved = JsonSerializer.Deserialize<List<AttendanceRecord>>(json);
            if (saved is { Count: > 0 })
            {
                _records.AddRange(saved);
                NotifyChanged();
            }
        }
        catch (JsonException)
        {
            await storage.RemoveAsync(StorageKey);
        }
    }

    public ValueTask SaveAsync() => storage.SetAsync(StorageKey, JsonSerializer.Serialize(_records));

    private void NotifyChanged() => OnChange?.Invoke();
}
