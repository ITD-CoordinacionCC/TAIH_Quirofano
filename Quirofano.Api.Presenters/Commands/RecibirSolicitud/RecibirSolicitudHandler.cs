using System.Data.Common;
using MediatR;
using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Domain.dtos.requests;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Domain.Entidades;
using Quirofano.Api.Presenters.Interfaces;
using Quirofano.Api.Presenters.Resultados;

namespace Quirofano.Api.Presenters.Commands.RecibirSolicitud;

/// <summary>
/// Guarda la solicitud y su sangre de estabilización en una sola transacción. Un reenvío con el
/// mismo claveOrigen regresa la solicitud que ya existía (REC-005).
/// </summary>
public sealed class RecibirSolicitudHandler(IConexiones conexiones, ISolicitudesRepository solicitudes, IHoraLocal hora)
    : IRequestHandler<RecibirSolicitudCommand, Resultado<SolicitudRecibidaResponse>>
{
    public async Task<Resultado<SolicitudRecibidaResponse>> Handle(RecibirSolicitudCommand command, CancellationToken cancelacion)
    {
        var errores = ReglasSolicitud.Validar(command.Datos, command.ModuloCuenta);
        if (errores.Count > 0)
        {
            return Resultado<SolicitudRecibidaResponse>.Fallo(TipoFalla.Validacion, errores);
        }

        await using var conexion = await conexiones.AbrirEscrituraAsync(cancelacion);
        await using var transaccion = await conexion.BeginTransactionAsync(cancelacion);
        var procedimientoId = await solicitudes.ObtenerProcedimientoIdAsync(transaccion, command.Datos.ClaveProcedimiento!, cancelacion);
        if (procedimientoId is null)
        {
            return Resultado<SolicitudRecibidaResponse>.Fallo(
                TipoFalla.Validacion, [new ErrorResultado(CodigosError.ProcedimientoInvalido, Mensajes.ProcedimientoInvalido)]);
        }

        var guardada = await solicitudes.InsertarAsync(transaccion, Crear(command.Datos, procedimientoId.Value), cancelacion);
        var respuesta = guardada is null
            ? await ReenvioAsync(transaccion, command.Datos, cancelacion)
            : await NuevaAsync(transaccion, guardada, command.Datos, cancelacion);
        await transaccion.CommitAsync(cancelacion);
        return Resultado<SolicitudRecibidaResponse>.Exito(respuesta);
    }

    private async Task<SolicitudRecibidaResponse> NuevaAsync(
        DbTransaction transaccion, SolicitudCirugia guardada, RecibirSolicitudRequest datos, CancellationToken cancelacion)
    {
        var sangre = (datos.SangreEstabilizacion ?? []).ConvertAll(elemento => new SangreEstabilizacion
        {
            FolioBancoSangre = elemento.FolioBancoSangre!.Trim(),
            Componente = ReglasSolicitud.Componente(elemento.Componente)!,
            Solicitadas = (short)elemento.Solicitadas!.Value,
            Entregadas = (short)elemento.Entregadas!.Value,
            Pendientes = (short)elemento.Pendientes!.Value,
        });
        await solicitudes.GuardarSangreEstabilizacionAsync(transaccion, guardada.Id, sangre, cancelacion);
        return await ResponderAsync(transaccion, guardada, esNueva: true, cancelacion);
    }

    private async Task<SolicitudRecibidaResponse> ReenvioAsync(
        DbTransaction transaccion, RecibirSolicitudRequest datos, CancellationToken cancelacion)
    {
        var existente = await solicitudes.ObtenerPorOrigenAsync(transaccion, datos.ModuloOrigen!, datos.ClaveOrigen!.Value, cancelacion);
        return await ResponderAsync(transaccion, existente, esNueva: false, cancelacion);
    }

    /// <summary>QX-02.2: los avisos se calculan también en un reenvío, porque el primero pudo no llegar.</summary>
    private async Task<SolicitudRecibidaResponse> ResponderAsync(
        DbTransaction transaccion, SolicitudCirugia solicitud, bool esNueva, CancellationToken cancelacion)
    {
        var empalmes = await solicitudes.ConsultarEmpalmesAsync(transaccion, solicitud.PacienteUuid, solicitud.Id, cancelacion);
        return new SolicitudRecibidaResponse(solicitud.Folio, solicitud.Estado, solicitud.FechaSolicitud, ReglasSolicitud.Avisos(empalmes))
        {
            EsNueva = esNueva,
        };
    }

    private SolicitudCirugia Crear(RecibirSolicitudRequest datos, long procedimientoId)
    {
        var componente = datos.RequiereSangre == true ? ReglasSolicitud.Componente(datos.ComponenteSangre) : null;
        return new SolicitudCirugia
        {
            ModuloOrigen = datos.ModuloOrigen!,
            FolioReferencia = datos.FolioReferencia!.Trim(),
            ClaveOrigen = datos.ClaveOrigen,
            PacienteUuid = datos.PacienteUuid!.Value,
            MedicoSolicitanteUuid = datos.MedicoSolicitanteUuid,
            ProcedimientoId = procedimientoId,
            Diagnostico = datos.Diagnostico!.Trim(),
            Cie10 = datos.Cie10!.Trim(),
            TipoCirugia = datos.TipoCirugia!,
            EdadPaciente = (short?)datos.EdadPaciente,
            PacienteEmbarazada = datos.PacienteEmbarazada,
            RequiereSangre = datos.RequiereSangre!.Value,
            ComponenteSangre = componente,
            UnidadesSangre = componente is null ? null : (short?)datos.UnidadesSangre,
            Estado = Solicitudes.Solicitada,
            FechaSolicitud = hora.Ahora(),
        };
    }
}
