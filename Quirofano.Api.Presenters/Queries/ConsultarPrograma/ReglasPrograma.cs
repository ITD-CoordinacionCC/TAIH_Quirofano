using System.Globalization;
using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Domain.POCOS;
using Quirofano.Api.Presenters.Resultados;

namespace Quirofano.Api.Presenters.Queries.ConsultarPrograma;

/// <summary>Reglas de la consulta del programa del día (QX-19.1).</summary>
public static class ReglasPrograma
{
    private const int ClaveSalaMaxima = 10;

    /// <summary>La fecha como yyyy-MM-dd; la sala, de hasta 10 caracteres; el estado, del catálogo.</summary>
    public static (FiltroPrograma? Filtro, List<ErrorResultado> Errores) Validar(string? fecha, string? claveSala, string? estado)
    {
        var valida = DateOnly.TryParseExact(fecha, ProgramaQuirurgico.FormatoFecha, CultureInfo.InvariantCulture, DateTimeStyles.None, out var dia);
        var reglas = new List<(bool Falla, string Codigo, string Mensaje)>
        {
            (!valida, CodigosError.FechaInvalida, Mensajes.FechaInvalida),
            (claveSala is { Length: > ClaveSalaMaxima }, CodigosError.FiltroProgramaInvalido, Mensajes.FiltroSalaInvalido),
            (estado is not null && !EstadosCirugia.Todos.Contains(estado), CodigosError.FiltroProgramaInvalido, Mensajes.FiltroEstadoInvalido),
        };
        var errores = reglas.Where(r => r.Falla).Select(r => new ErrorResultado(r.Codigo, r.Mensaje)).ToList();
        return (errores.Count == 0 ? new FiltroPrograma(dia, claveSala, estado) : null, errores);
    }

    public static CirugiaProgramaResponse ARespuesta(CirugiaDelPrograma cirugia) => new(
        cirugia.Folio, cirugia.ClaveSala, cirugia.Procedimiento, cirugia.TipoCirugia, cirugia.PacienteUuid,
        cirugia.InicioProgramado, cirugia.FinProgramado, cirugia.Estado);

    public static CirugiaProgramaV1Response ARespuestaV1(CirugiaDelPrograma cirugia) => new(
        cirugia.Folio, cirugia.PacienteUuid, cirugia.ClaveSala, cirugia.Procedimiento,
        cirugia.InicioProgramado, cirugia.FinProgramado, cirugia.Estado);
}
