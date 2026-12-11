using System.Globalization;
using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Domain.dtos.requests;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Domain.Entidades;
using Quirofano.Api.Domain.POCOS;
using Quirofano.Api.Presenters.Resultados;

namespace Quirofano.Api.Presenters.Commands;

/// <summary>Reglas de la programación de una cirugía (QX-03).</summary>
public static class ReglasProgramacion
{
    private const string FormatoHora = "yyyy-MM-dd HH:mm";
    private const string PrioridadNormal = "NORMAL";
    private const string PrioridadUrgente = "URGENTE";

    public static List<ErrorResultado> Validar(ProgramarCirugiaRequest datos, DateTime ahora)
    {
        List<ErrorResultado> errores = [];
        if (!ReglasSolicitud.TextoCabe(datos.ClaveSala, Sala.ColumnaClaveSala.Tamano))
        {
            errores.Add(new ErrorResultado(CodigosError.ClaveSalaInvalida, Mensajes.ClaveSalaInvalida));
        }

        if (datos.InicioProgramado is not { Kind: DateTimeKind.Unspecified } inicio || inicio <= ahora)
        {
            errores.Add(new ErrorResultado(CodigosError.InicioProgramadoInvalido, Mensajes.InicioProgramadoInvalido));
        }

        return errores;
    }

    /// <summary>QX-03.4: solo se programa una solicitud que sigue pendiente.</summary>
    public static Resultado<CirugiaProgramadaResponse>? Rechazo(SolicitudPorProgramar? solicitud, string folio) =>
        solicitud switch
        {
            null => Falla(TipoFalla.NoEncontrado, CodigosError.SolicitudNoEncontrada, Mensajes.SolicitudNoEncontrada, folio),
            { Estado: not Solicitudes.Solicitada } => Falla(
                TipoFalla.Conflicto, CodigosError.SolicitudNoPendiente, Mensajes.SolicitudNoPendiente, folio, solicitud.Estado),
            _ => null,
        };

    /// <summary>Prioridad para Banco de Sangre: NORMAL en electivas y URGENTE en lo demás (equipo.md).</summary>
    public static PedidoSangre PedidoSangre(SolicitudPorProgramar solicitud) => new(
        solicitud.Clave,
        solicitud.PacienteUuid,
        solicitud.ComponenteSangre!,
        solicitud.UnidadesSangre!.Value,
        solicitud.TipoCirugia == Solicitudes.Electiva ? PrioridadNormal : PrioridadUrgente);

    public static Resultado<CirugiaProgramadaResponse> Falla(TipoFalla tipo, string codigo, string formato, params object[] datos) =>
        Resultado<CirugiaProgramadaResponse>.Fallo(
            tipo, [new ErrorResultado(codigo, string.Format(CultureInfo.InvariantCulture, formato, datos))]);

    public static Resultado<CirugiaProgramadaResponse> SalaOcupada(string claveSala, DateTime inicio, DateTime fin) =>
        Falla(TipoFalla.Duplicado, CodigosError.SalaOcupada, Mensajes.SalaOcupada,
            claveSala, inicio.ToString(FormatoHora, CultureInfo.InvariantCulture), fin.ToString(FormatoHora, CultureInfo.InvariantCulture));

    public static CirugiaProgramadaResponse ARespuesta(CirugiaPorConfirmar programada) => new(
        programada.Cirugia.Folio,
        programada.Solicitud.Folio,
        programada.Cirugia.Estado,
        programada.ClaveSala,
        programada.Cirugia.InicioProgramado,
        programada.Cirugia.FinProgramado,
        programada.Solicitud.DuracionMinutos,
        programada.Cirugia.FolioBancoSangre,
        programada.Cirugia.FolioReservaCama,
        programada.Retrasos.ConvertAll(r => new CirugiaRetrasadaResponse(r.Folio, r.InicioProgramado, r.FinProgramado)));
}
