using System.ComponentModel.DataAnnotations;

namespace Quirofano.Web.Models;

/// <summary>
/// Formulario del anestesiólogo (QX-08.1). Trae renglones fijos de medicamentos y eventos; los
/// que quedan vacíos no se envían. La API vuelve a validar todo (QX-08.2).
/// </summary>
public sealed class AnestesiaForm
{
    public const int Renglones = 3;

    [Required(ErrorMessage = "Falta la cirugía.")]
    public string FolioCirugia { get; set; } = string.Empty;

    [Required(ErrorMessage = "El anestesiólogo es obligatorio.")]
    [Display(Name = "Anestesiólogo")]
    public Guid? AnestesiologoUuid { get; set; }

    [Required(ErrorMessage = "El tipo de anestesia es obligatorio.")]
    [Display(Name = "Tipo de anestesia")]
    public string TipoAnestesia { get; set; } = string.Empty;

    [Required(ErrorMessage = "La clasificación ASA es obligatoria.")]
    [Display(Name = "Clasificación ASA")]
    public int? ClasificacionAsa { get; set; }

    [Required(ErrorMessage = "La hora de inicio de la anestesia es obligatoria.")]
    [Display(Name = "Hora de inicio")]
    public DateTime? HoraInicio { get; set; }

    [Display(Name = "Hora de fin")]
    public DateTime? HoraFin { get; set; }

    public List<MedicamentoForm> Medicamentos { get; set; } = [];

    public List<EventoForm> Eventos { get; set; } = [];
}

public sealed class MedicamentoForm
{
    public string? Nombre { get; set; }

    public string? Dosis { get; set; }

    public string? Via { get; set; }

    public bool Vacio => string.IsNullOrWhiteSpace(Nombre) && string.IsNullOrWhiteSpace(Dosis) && string.IsNullOrWhiteSpace(Via);
}

public sealed class EventoForm
{
    public DateTime? Hora { get; set; }

    public string? Descripcion { get; set; }

    public bool Vacio => Hora is null && string.IsNullOrWhiteSpace(Descripcion);
}
