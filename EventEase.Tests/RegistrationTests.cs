using System.ComponentModel.DataAnnotations;
using EventEase.Models;
using EventEase.Services;

namespace EventEase.Tests;

/// <summary>Comprueba que el formulario de registro gestiona los errores correctamente.</summary>
public class RegistrationTests
{
    private static readonly DateTimeOffset Now = new(2026, 7, 19, 10, 0, 0, TimeSpan.Zero);

    private static AttendanceService NewService() => new(new FakeStorage(), new FakeClock(Now));

    private static Attendee Valid(string email = "ana@correo.com", string evento = "ai-dev") => new()
    {
        Nombre = "Ana López",
        Email = email,
        EventoId = evento,
        AceptaTerminos = true,
    };

    private static List<string> Validate(Attendee a)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(a, new ValidationContext(a), results, validateAllProperties: true);
        return [.. results.Select(r => r.ErrorMessage!)];
    }

    [Fact]
    public void Registro_valido_es_aceptado()
    {
        var result = NewService().Register(Valid());

        Assert.True(result.Success);
        Assert.Contains("Ana López", result.Message);
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    [InlineData("ab")]
    public void Nombre_invalido_produce_error(string nombre)
    {
        var a = Valid();
        a.Nombre = nombre;

        Assert.Contains(Validate(a), m => m.Contains("nombre", StringComparison.OrdinalIgnoreCase));
        Assert.False(NewService().Register(a).Success);
    }

    [Theory]
    [InlineData("")]
    [InlineData("sin-arroba")]
    [InlineData("falta-dominio@")]
    [InlineData("@sin-usuario.com")]
    public void Email_invalido_produce_error(string email)
    {
        var a = Valid(email);

        Assert.NotEmpty(Validate(a));
        Assert.False(NewService().Register(a).Success);
    }

    [Fact]
    public void Telefono_no_numerico_produce_error()
    {
        var a = Valid();
        a.Telefono = "no-es-telefono";

        Assert.Contains(Validate(a), m => m.Contains("teléfono", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void Telefono_vacio_es_valido_por_ser_opcional()
    {
        var a = Valid();
        a.Telefono = null;

        Assert.Empty(Validate(a));
    }

    [Fact]
    public void Terminos_sin_aceptar_produce_error()
    {
        var a = Valid();
        a.AceptaTerminos = false;

        Assert.Contains(Validate(a), m => m.Contains("términos", StringComparison.OrdinalIgnoreCase));
        Assert.False(NewService().Register(a).Success);
    }

    [Fact]
    public void Evento_inexistente_es_rechazado()
    {
        var a = Valid(evento: "no-existe");

        var result = NewService().Register(a);

        Assert.False(result.Success);
        Assert.Contains("no existe", result.Message);
    }

    [Fact]
    public void Email_duplicado_en_el_mismo_evento_es_rechazado()
    {
        var service = NewService();
        service.Register(Valid());

        var result = service.Register(Valid("ANA@Correo.com"));

        Assert.False(result.Success);
        Assert.Contains("ya está registrado", result.Message);
    }

    [Fact]
    public void Mismo_email_en_otro_evento_si_es_aceptado()
    {
        var service = NewService();
        service.Register(Valid(evento: "ai-dev"));

        Assert.True(service.Register(Valid(evento: "ux-lab")).Success);
    }

    [Fact]
    public void Cupo_lleno_bloquea_nuevos_registros()
    {
        var service = NewService();
        var cupo = service.FindEvent("blz-101")!.Cupo;

        for (var i = 0; i < cupo; i++)
            Assert.True(service.Register(Valid($"p{i}@correo.com", "blz-101")).Success);

        var result = service.Register(Valid("extra@correo.com", "blz-101"));

        Assert.False(result.Success);
        Assert.Contains("cupo", result.Message);
    }

    [Fact]
    public void Registro_normaliza_email_y_espacios()
    {
        var service = NewService();
        var a = Valid("Ana@Correo.COM");
        a.Nombre = "  Ana López  ";

        service.Register(a);

        var stored = service.Records.Single().Attendee;
        Assert.Equal("ana@correo.com", stored.Email);
        Assert.Equal("Ana López", stored.Nombre);
    }
}
