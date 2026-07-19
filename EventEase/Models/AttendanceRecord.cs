namespace EventEase.Models;

/// <summary>Registro de un asistente en un evento, con su estado de asistencia.</summary>
public class AttendanceRecord
{
    public required Attendee Attendee { get; init; }
    public required DateTimeOffset RegisteredAt { get; init; }
    public DateTimeOffset? CheckedInAt { get; set; }
    public DateTimeOffset? CheckedOutAt { get; set; }

    public bool IsPresent => CheckedInAt is not null && CheckedOutAt is null;
}

/// <summary>Resumen de participación de un evento.</summary>
public record AttendanceStats(int Registrados, int Presentes, int Retirados)
{
    public int PorcentajeAsistencia => Registrados == 0 ? 0 : (Presentes + Retirados) * 100 / Registrados;
}
