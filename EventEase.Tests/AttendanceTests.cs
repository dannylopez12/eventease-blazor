using EventEase.Models;
using EventEase.Services;

namespace EventEase.Tests;

/// <summary>Comprueba el rastreador de asistencia: check-in, check-out y estadísticas.</summary>
public class AttendanceTests
{
    private static readonly DateTimeOffset Now = new(2026, 7, 19, 10, 0, 0, TimeSpan.Zero);
    private const string Evento = "ai-dev";

    private static Attendee Attendee(string email) => new()
    {
        Nombre = "Participante",
        Email = email,
        EventoId = Evento,
        AceptaTerminos = true,
    };

    private static (AttendanceService Service, FakeStorage Storage, FakeClock Clock) NewService()
    {
        var storage = new FakeStorage();
        var clock = new FakeClock(Now);
        return (new AttendanceService(storage, clock), storage, clock);
    }

    [Fact]
    public void CheckIn_marca_al_asistente_como_presente()
    {
        var (service, _, _) = NewService();
        service.Register(Attendee("a@correo.com"));
        var id = service.Records.Single().Attendee.Id;

        Assert.True(service.CheckIn(id));
        Assert.True(service.Records.Single().IsPresent);
    }

    [Fact]
    public void CheckIn_repetido_es_ignorado()
    {
        var (service, _, _) = NewService();
        service.Register(Attendee("a@correo.com"));
        var id = service.Records.Single().Attendee.Id;
        service.CheckIn(id);

        Assert.False(service.CheckIn(id));
    }

    [Fact]
    public void CheckIn_de_un_id_desconocido_no_falla()
    {
        var (service, _, _) = NewService();

        Assert.False(service.CheckIn("no-existe"));
    }

    [Fact]
    public void CheckOut_requiere_un_check_in_previo()
    {
        var (service, _, _) = NewService();
        service.Register(Attendee("a@correo.com"));
        var id = service.Records.Single().Attendee.Id;

        Assert.False(service.CheckOut(id));

        service.CheckIn(id);
        Assert.True(service.CheckOut(id));
        Assert.False(service.Records.Single().IsPresent);
    }

    [Fact]
    public void Las_estadisticas_reflejan_el_estado_del_evento()
    {
        var (service, _, _) = NewService();
        foreach (var i in Enumerable.Range(0, 4))
            service.Register(Attendee($"p{i}@correo.com"));

        var ids = service.RecordsFor(Evento).Select(r => r.Attendee.Id).ToList();
        service.CheckIn(ids[0]);
        service.CheckIn(ids[1]);
        service.CheckIn(ids[2]);
        service.CheckOut(ids[2]);

        var stats = service.StatsFor(Evento);

        Assert.Equal(4, stats.Registrados);
        Assert.Equal(2, stats.Presentes);
        Assert.Equal(1, stats.Retirados);
        Assert.Equal(75, stats.PorcentajeAsistencia);
    }

    [Fact]
    public void Un_evento_sin_registros_reporta_cero()
    {
        var (service, _, _) = NewService();

        var stats = service.StatsFor(Evento);

        Assert.Equal(0, stats.Registrados);
        Assert.Equal(0, stats.PorcentajeAsistencia);
    }

    [Fact]
    public void Los_eventos_no_mezclan_sus_asistentes()
    {
        var (service, _, _) = NewService();
        service.Register(Attendee("a@correo.com"));
        var otro = Attendee("b@correo.com");
        otro.EventoId = "ux-lab";
        service.Register(otro);

        Assert.Single(service.RecordsFor(Evento));
        Assert.Single(service.RecordsFor("ux-lab"));
    }

    [Fact]
    public async Task La_asistencia_se_recupera_tras_recargar()
    {
        var (service, storage, clock) = NewService();
        service.Register(Attendee("a@correo.com"));
        service.CheckIn(service.Records.Single().Attendee.Id);
        await service.SaveAsync();

        var recargado = new AttendanceService(storage, clock);
        await recargado.InitializeAsync();

        Assert.Single(recargado.Records);
        Assert.True(recargado.Records.Single().IsPresent);
    }

    [Fact]
    public async Task Datos_corruptos_no_rompen_el_rastreador()
    {
        var (_, storage, clock) = NewService();
        await storage.SetAsync(AttendanceService.StorageKey, "[[[");

        var service = new AttendanceService(storage, clock);
        await service.InitializeAsync();

        Assert.Empty(service.Records);
    }

    [Fact]
    public void Cada_cambio_notifica_a_la_UI_una_sola_vez()
    {
        var (service, _, _) = NewService();
        var cambios = 0;
        service.OnChange += () => cambios++;

        service.Register(Attendee("a@correo.com"));
        service.CheckIn(service.Records.Single().Attendee.Id);
        service.CheckIn(service.Records.Single().Attendee.Id); // ignorado

        Assert.Equal(2, cambios);
    }
}
