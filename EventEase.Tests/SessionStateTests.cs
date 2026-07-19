using EventEase.Services;

namespace EventEase.Tests;

/// <summary>Confirma que la gestión de estado garantiza la continuidad de la sesión.</summary>
public class SessionStateTests
{
    private static readonly DateTimeOffset Now = new(2026, 7, 19, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task Inicia_sin_sesion_activa()
    {
        var session = new SessionState(new FakeStorage(), new FakeClock(Now));

        await session.InitializeAsync();

        Assert.False(session.IsAuthenticated);
        Assert.Null(session.Current);
    }

    [Fact]
    public async Task SignIn_crea_la_sesion_y_notifica_a_la_UI()
    {
        var session = new SessionState(new FakeStorage(), new FakeClock(Now));
        var notificaciones = 0;
        session.OnChange += () => notificaciones++;

        await session.SignInAsync("  Ana López  ", "  ANA@correo.com ");

        Assert.True(session.IsAuthenticated);
        Assert.Equal("Ana López", session.Current!.Nombre);
        Assert.Equal("ana@correo.com", session.Current.Email);
        Assert.Equal(1, notificaciones);
    }

    [Fact]
    public async Task La_sesion_sobrevive_a_una_recarga_de_pagina()
    {
        var storage = new FakeStorage();
        var clock = new FakeClock(Now);

        await new SessionState(storage, clock).SignInAsync("Ana", "ana@correo.com");

        // Nueva instancia = la app se volvió a cargar en el navegador.
        var recargada = new SessionState(storage, clock);
        await recargada.InitializeAsync();

        Assert.True(recargada.IsAuthenticated);
        Assert.Equal("Ana", recargada.Current!.Nombre);
    }

    [Fact]
    public async Task La_sesion_caduca_tras_el_tiempo_de_inactividad()
    {
        var storage = new FakeStorage();
        var clock = new FakeClock(Now);
        await new SessionState(storage, clock).SignInAsync("Ana", "ana@correo.com");

        clock.Advance(SessionState.IdleTimeout + TimeSpan.FromMinutes(1));
        var recargada = new SessionState(storage, clock);
        await recargada.InitializeAsync();

        Assert.False(recargada.IsAuthenticated);
        Assert.False(storage.Contains(SessionState.StorageKey));
    }

    [Fact]
    public async Task Touch_renueva_la_sesion_y_evita_que_caduque()
    {
        var storage = new FakeStorage();
        var clock = new FakeClock(Now);
        var session = new SessionState(storage, clock);
        await session.SignInAsync("Ana", "ana@correo.com");

        // Actividad periódica antes de llegar al límite.
        for (var i = 0; i < 3; i++)
        {
            clock.Advance(TimeSpan.FromMinutes(20));
            await session.TouchAsync();
        }

        var recargada = new SessionState(storage, clock);
        await recargada.InitializeAsync();

        Assert.True(recargada.IsAuthenticated);
    }

    [Fact]
    public async Task SignOut_limpia_memoria_y_almacenamiento()
    {
        var storage = new FakeStorage();
        var session = new SessionState(storage, new FakeClock(Now));
        await session.SignInAsync("Ana", "ana@correo.com");

        await session.SignOutAsync();

        Assert.False(session.IsAuthenticated);
        Assert.False(storage.Contains(SessionState.StorageKey));
    }

    [Fact]
    public async Task Datos_corruptos_no_rompen_la_app()
    {
        var storage = new FakeStorage();
        await storage.SetAsync(SessionState.StorageKey, "{esto no es json}");
        var session = new SessionState(storage, new FakeClock(Now));

        await session.InitializeAsync();

        Assert.False(session.IsAuthenticated);
        Assert.False(storage.Contains(SessionState.StorageKey));
    }
}
