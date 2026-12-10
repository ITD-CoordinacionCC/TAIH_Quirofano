namespace Quirofano.Api.Domain.dtos.responses;

/// <summary>
/// La nota postoperatoria de una cirugía: su estado, el procedimiento programado, los cirujanos del
/// equipo, las cuentas del conteo (null si no hay conteo) y, si ya se registró, la nota.
/// </summary>
public sealed record NotaCirugiaResponse(
    string FolioCirugia,
    string EstadoCirugia,
    string ProcedimientoProgramado,
    List<IntegranteEquipoResponse> Cirujanos,
    bool? CuentaGasasCorrecta,
    bool? CuentaInstrumentalCorrecta,
    NotaPostoperatoriaResponse? Nota);

/// <summary>Nota postoperatoria (QX-09.1): folioDocumento es el que dio Expediente.</summary>
public sealed record NotaPostoperatoriaResponse(
    string FolioCirugia,
    string ProcedimientoRealizado,
    string Hallazgos,
    int SangradoMl,
    string Complicaciones,
    List<string> PiezasPatologia,
    bool CuentaGasasCorrecta,
    bool CuentaInstrumentalCorrecta,
    Guid CirujanoUuid,
    string FolioDocumento,
    string Responsable,
    DateTime RegistradaEn);
