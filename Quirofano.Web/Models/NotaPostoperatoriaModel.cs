namespace Quirofano.Web.Models;

/// <summary>Nota postoperatoria de una cirugía (QX-09): cirujanos del equipo, cuentas del conteo y la nota, si ya se registró.</summary>
public sealed record NotaCirugiaModel(
    string FolioCirugia,
    string EstadoCirugia,
    string ProcedimientoProgramado,
    List<IntegranteEquipoModel> Cirujanos,
    bool? CuentaGasasCorrecta,
    bool? CuentaInstrumentalCorrecta,
    NotaPostoperatoriaModel? Nota);

/// <summary>Nota postoperatoria (QX-09.1) con el folio del documento en Expediente.</summary>
public sealed record NotaPostoperatoriaModel(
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
