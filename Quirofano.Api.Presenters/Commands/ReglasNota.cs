using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Domain.dtos.requests;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Domain.Entidades;
using Quirofano.Api.Domain.POCOS;
using Quirofano.Api.Presenters.Resultados;

namespace Quirofano.Api.Presenters.Commands;

/// <summary>Reglas de la nota postoperatoria (QX-09).</summary>
public static class ReglasNota
{
    /// <summary>
    /// QX-09.2: señala todos los datos que le faltan a la nota, uno por error, para que el cirujano
    /// los complete y la vuelva a enviar; después revisa los valores. Regresa null si está completa.
    /// </summary>
    public static Resultado<NotaPostoperatoriaResponse>? Validar(RegistrarNotaRequest datos)
    {
        var faltantes = new List<(bool Falta, string Mensaje)>
        {
            (string.IsNullOrWhiteSpace(datos.ProcedimientoRealizado), Mensajes.FaltaProcedimientoRealizado),
            (string.IsNullOrWhiteSpace(datos.Hallazgos), Mensajes.FaltanHallazgos),
            (datos.SangradoMl is null, Mensajes.FaltaSangrado),
            (string.IsNullOrWhiteSpace(datos.Complicaciones), Mensajes.FaltanComplicaciones),
            (datos.CirujanoUuid is null, Mensajes.FaltaCirujano),
        };
        var invalidos = new List<(bool Falla, string Mensaje)>
        {
            (Largo(datos.ProcedimientoRealizado) > NotaPostoperatoriaRegistrada.ColumnaProcedimientoRealizado.Tamano
                || Largo(datos.Hallazgos) > NotaPostoperatoriaRegistrada.ColumnaHallazgos.Tamano
                || Largo(datos.Complicaciones) > NotaPostoperatoriaRegistrada.ColumnaComplicaciones.Tamano, Mensajes.NotaTextoLargo),
            (datos.SangradoMl is < 0 or > NotaPostoperatoria.SangradoMaximoMl, Mensajes.SangradoInvalido),
            (!(datos.PiezasPatologia ?? []).TrueForAll(PiezaValida), Mensajes.PiezaInvalida),
        };
        var errores = faltantes.Where(f => f.Falta).Select(f => new ErrorResultado(CodigosError.NotaIncompleta, f.Mensaje))
            .Concat(invalidos.Where(i => i.Falla).Select(i => new ErrorResultado(CodigosError.NotaInvalida, i.Mensaje)))
            .ToList();
        return errores.Count == 0 ? null : Resultado<NotaPostoperatoriaResponse>.Fallo(TipoFalla.Validacion, errores);
    }

    /// <summary>La nota es de una cirugía terminada, firmada por un cirujano de su equipo.</summary>
    public static Resultado<NotaPostoperatoriaResponse>? ValidarCirugia(CirugiaConPaciente cirugia, bool esCirujano, Guid cirujano) =>
        (cirugia.Estado, esCirujano) switch
        {
            (not EstadosCirugia.Terminada, _) => ReglasCirugiaSegura.Falla<NotaPostoperatoriaResponse>(
                TipoFalla.Conflicto, CodigosError.EstadoCirugiaInvalido, Mensajes.EstadoCirugiaInvalido, cirugia.Folio, cirugia.Estado),
            (_, false) => ReglasCirugiaSegura.Falla<NotaPostoperatoriaResponse>(
                TipoFalla.Validacion, CodigosError.NotaInvalida, Mensajes.CirujanoInvalido, cirujano, cirugia.Folio),
            _ => null,
        };

    /// <summary>Las cuentas de gasas e instrumental de la nota salen del conteo de la cirugía (QX-07.5).</summary>
    public static NotaPostoperatoriaResponse ARespuesta(
        string folio, NotaPostoperatoriaRegistrada nota, List<PiezaPatologia> piezas, ConteoQuirurgico conteo) => new(
        folio,
        nota.ProcedimientoRealizado,
        nota.Hallazgos,
        nota.SangradoMl,
        nota.Complicaciones,
        piezas.ConvertAll(pieza => pieza.Descripcion),
        CuentaGasasCorrecta(conteo),
        CuentaInstrumentalCorrecta(conteo),
        nota.CirujanoUuid,
        nota.FolioDocumento,
        nota.Responsable,
        nota.RegistradaEn);

    public static bool CuentaGasasCorrecta(ConteoQuirurgico conteo) => conteo.GasasContadas == conteo.GasasEntregadas;

    public static bool CuentaInstrumentalCorrecta(ConteoQuirurgico conteo) => conteo.InstrumentalContado == conteo.InstrumentalEntregado;

    private static int Largo(string? texto) => texto?.Trim().Length ?? 0;

    private static bool PiezaValida(string? pieza) =>
        !string.IsNullOrWhiteSpace(pieza) && pieza.Trim().Length <= PiezaPatologia.ColumnaDescripcion.Tamano;
}
