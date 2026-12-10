namespace Quirofano.Web.Models;

/// <summary>Lista de cirugía segura de una cirugía (QX-07).</summary>
public sealed record ListaCirugiaSeguraModel(
    string FolioCirugia, string EstadoCirugia, string? SiguienteFase, List<FaseModel> Fases, ConteoModel? Conteo);

/// <summary>Una fase con sus puntos y, si ya se registró, quién y cuándo.</summary>
public sealed record FaseModel(string Fase, List<string> Puntos, bool Registrada, string? Responsable, DateTime? RegistradaEn);

/// <summary>Conteo de gasas e instrumental (QX-07.5).</summary>
public sealed record ConteoModel(
    string FolioCirugia,
    int GasasEntregadas,
    int GasasContadas,
    int InstrumentalEntregado,
    int InstrumentalContado,
    int InstrumentalNoUtilizado,
    bool CuentaCorrecta,
    string Responsable,
    DateTime RegistradoEn);

/// <summary>Fase recién registrada.</summary>
public sealed record FaseRegistradaModel(string FolioCirugia, string Fase, string Responsable, DateTime RegistradaEn, string EstadoCirugia);

/// <summary>Cirugía terminada (QX-07.6).</summary>
public sealed record CirugiaTerminadaModel(string FolioCirugia, string Estado);
