using System.Data.Common;
using MediatR;
using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Domain.Entidades;
using Quirofano.Api.Domain.POCOS;
using Quirofano.Api.Presenters.Interfaces;
using Quirofano.Api.Presenters.Resultados;

namespace Quirofano.Api.Presenters.Commands.ProgramarCirugia;

/// <summary>
/// Programa la solicitud en una sola transacción: guarda la cirugía, pide la sangre a Banco de
/// Sangre y la cama a Piso, y solo entonces confirma. Si un módulo no responde, no queda nada
/// guardado; al reintentar se mandan las mismas claves de origen, así que no se duplican pedidos.
/// </summary>
public sealed class ProgramarCirugiaHandler(
    IConexiones conexiones,
    ICirugiasRepository cirugias,
    IBancoSangreCliente bancoSangre,
    IPisoCliente piso,
    IHoraLocal hora) : IRequestHandler<ProgramarCirugiaCommand, Resultado<CirugiaProgramadaResponse>>
{
    public async Task<Resultado<CirugiaProgramadaResponse>> Handle(ProgramarCirugiaCommand command, CancellationToken cancelacion)
    {
        var errores = ReglasProgramacion.Validar(command.Datos, hora.Ahora());
        if (errores.Count > 0)
        {
            return Resultado<CirugiaProgramadaResponse>.Fallo(TipoFalla.Validacion, errores);
        }

        await using var conexion = await conexiones.AbrirEscrituraAsync(cancelacion);
        await using var transaccion = await conexion.BeginTransactionAsync(cancelacion);
        var solicitud = command.FolioSolicitud.Length <= SolicitudCirugia.ColumnaFolio.Tamano
            ? await cirugias.ObtenerSolicitudAsync(transaccion, command.FolioSolicitud, cancelacion)
            : null;
        return ReglasProgramacion.Rechazo(solicitud, command.FolioSolicitud)
            ?? await ProgramarAsync(transaccion, solicitud!, command, cancelacion);
    }

    private async Task<Resultado<CirugiaProgramadaResponse>> ProgramarAsync(
        DbTransaction transaccion, SolicitudPorProgramar solicitud, ProgramarCirugiaCommand command, CancellationToken cancelacion)
    {
        var claveSala = command.Datos.ClaveSala!;
        var salaId = await cirugias.ObtenerSalaIdAsync(transaccion, claveSala, cancelacion);
        if (salaId is null)
        {
            return ReglasProgramacion.Falla(TipoFalla.NoEncontrado, CodigosError.SalaNoEncontrada, Mensajes.SalaNoEncontrada, claveSala);
        }

        var inicio = command.Datos.InicioProgramado!.Value;
        var fin = inicio.AddMinutes(solicitud.DuracionMinutos);
        var cirugia = await cirugias.InsertarAsync(transaccion, new Cirugia
        {
            SalaId = salaId.Value,
            SolicitudId = solicitud.Id,
            Estado = EstadosCirugia.Programada,
            InicioProgramado = inicio,
            FinProgramado = fin,
        }, cancelacion);
        return cirugia is null
            ? ReglasProgramacion.SalaOcupada(claveSala, inicio, fin)
            : await PedirAOtrosModulosAsync(transaccion, cirugia, solicitud, claveSala, cancelacion);
    }

    /// <summary>QX-03.5 y QX-03.6: sangre si la cirugía la requiere, y siempre la cama de recuperación.</summary>
    private async Task<Resultado<CirugiaProgramadaResponse>> PedirAOtrosModulosAsync(
        DbTransaction transaccion, Cirugia cirugia, SolicitudPorProgramar solicitud, string claveSala, CancellationToken cancelacion)
    {
        var sangre = solicitud.RequiereSangre
            ? await bancoSangre.SolicitarSangreAsync(ReglasProgramacion.PedidoSangre(solicitud), cancelacion)
            : RespuestaModulo<string>.Exito(null);
        if (!sangre.Respondio)
        {
            return ReglasProgramacion.Falla(TipoFalla.ServicioExterno, CodigosError.BancoSangreNoDisponible, Mensajes.BancoSangreNoDisponible);
        }

        var cama = await piso.ReservarCamaAsync(
            new PedidoCama(solicitud.Clave, cirugia.Folio, solicitud.PacienteUuid, cirugia.FinProgramado), cancelacion);
        if (!cama.Respondio)
        {
            return ReglasProgramacion.Falla(TipoFalla.ServicioExterno, CodigosError.PisoNoDisponible, Mensajes.PisoNoDisponible);
        }

        cirugia.FolioBancoSangre = sangre.Valor;
        cirugia.FolioReservaCama = cama.Valor;
        await cirugias.ConfirmarAsync(transaccion, cirugia, cancelacion);
        await transaccion.CommitAsync(cancelacion);
        return Resultado<CirugiaProgramadaResponse>.Exito(ReglasProgramacion.ARespuesta(cirugia, solicitud, claveSala));
    }
}
