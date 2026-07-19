using System.ComponentModel.DataAnnotations;

namespace EventEase.Models;

/// <summary>Datos que el usuario captura en el formulario de registro.</summary>
public class Attendee
{
    public string Id { get; init; } = Guid.NewGuid().ToString("N")[..8];

    [Required(ErrorMessage = "El nombre es obligatorio.")]
    [StringLength(60, MinimumLength = 3, ErrorMessage = "El nombre debe tener entre 3 y 60 caracteres.")]
    public string Nombre { get; set; } = string.Empty;

    [Required(ErrorMessage = "El correo electrónico es obligatorio.")]
    [EmailAddress(ErrorMessage = "Ingrese un correo electrónico válido.")]
    public string Email { get; set; } = string.Empty;

    [RegularExpression(@"^[\d\s()+-]{7,20}$", ErrorMessage = "El teléfono debe tener entre 7 y 20 dígitos.")]
    public string? Telefono { get; set; }

    [Required(ErrorMessage = "Seleccione un evento.")]
    public string EventoId { get; set; } = string.Empty;

    [Range(typeof(bool), "true", "true", ErrorMessage = "Debe aceptar los términos para registrarse.")]
    public bool AceptaTerminos { get; set; }
}
