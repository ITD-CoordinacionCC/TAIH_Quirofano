namespace Quirofano.Api.Domain.dtos.responses;

/// <summary>Estado de la lista de cirugía segura de una cirugía (QX-07).</summary>
/// <param name="SiguienteFase">La fase que toca registrar; null cuando ya están las tres.</param>
public sealed record CirugiaSeguraResponse(
    string FolioCirugia, string EstadoCirugia, string? SiguienteFase, List<FaseResponse> Fases, ConteoResponse? Conteo);

/// <summary>Una fase con sus puntos; responsable y registradaEn van en null mientras no se registra.</summary>
public sealed record FaseResponse(string Fase, List<string> Puntos, bool Registrada, string? Responsable, DateTime? RegistradaEn);

/// <summary>Conteo de gasas e instrumental (QX-07.5).</summary>
public sealed record ConteoResponse(
    string FolioCirugia,
    int GasasEntregadas,
    int GasasContadas,
    int InstrumentalEntregado,
    int InstrumentalContado,
    int InstrumentalNoUtilizado,
    bool CuentaCorrecta,
    string Responsable,
    DateTime RegistradoEn);

/// <summary>Fase recién registrada y el estado en que quedó la cirugía (la pausa la deja en curso).</summary>
public sealed record FaseRegistradaResponse(
    string FolioCirugia, string Fase, string Responsable, DateTime RegistradaEn, string EstadoCirugia);

/// <summary>Cirugía terminada (QX-07.6).</summary>
public sealed record CirugiaTerminadaResponse(string FolioCirugia, string Estado);
