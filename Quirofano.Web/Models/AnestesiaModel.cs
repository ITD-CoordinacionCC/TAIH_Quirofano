namespace Quirofano.Web.Models;

/// <summary>Registro anestésico de una cirugía (QX-08): anestesiólogos del equipo y la anestesia, si ya se registró.</summary>
public sealed record AnestesiaCirugiaModel(
    string FolioCirugia, string EstadoCirugia, List<IntegranteEquipoModel> Anestesiologos, RegistroAnestesicoModel? Anestesia);

/// <summary>Registro anestésico (QX-08.1) con el folio de la nota en Expediente.</summary>
public sealed record RegistroAnestesicoModel(
    string FolioCirugia,
    string TipoAnestesia,
    int ClasificacionAsa,
    DateTime HoraInicio,
    DateTime? HoraFin,
    Guid AnestesiologoUuid,
    List<MedicamentoAnestesiaModel> Medicamentos,
    List<EventoAnestesiaModel> Eventos,
    string FolioDocumento,
    string Responsable,
    DateTime RegistradaEn);

public sealed record MedicamentoAnestesiaModel(string Nombre, string Dosis, string Via);

public sealed record EventoAnestesiaModel(DateTime Hora, string Descripcion);
