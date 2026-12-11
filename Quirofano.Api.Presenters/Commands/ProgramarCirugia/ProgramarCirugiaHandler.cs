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
/// Una emergencia en una sala ocupada pasa a otra sala libre; solo si no hay ninguna, recorre las
/// cirugías de menor prioridad de la sala elegida (QX-21.2).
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

        var horario = new Intervalo(command.Datos.InicioProgramado!.Value, command.Datos.InicioProgramado.Value.AddMinutes(solicitud.DuracionMinutos));
        var elegida = new SalaDestino { Id = salaId.Value, ClaveSala = claveSala };
        var lugar = solicitud.TipoCirugia == Solicitudes.Emergencia
            ? await BuscarLugarAsync(transaccion, elegida, solicitud, horario, cancelacion)
            : new LugarCirugia(elegida, []);
        var cirugia = lugar.Retrasos is null ? null : await cirugias.InsertarAsync(transaccion, new Cirugia
        {
            SalaId = lugar.Sala.Id,
            SolicitudId = solicitud.Id,
            Estado = EstadosCirugia.Programada,
            InicioProgramado = horario.Inicio,
            FinProgramado = horario.Fin,
        }, cancelacion);
        return cirugia is null
            ? ReglasProgramacion.SalaOcupada(claveSala, horario.Inicio, horario.Fin)
            : await PedirAOtrosModulosAsync(
                transaccion, new CirugiaPorConfirmar(cirugia, solicitud, lugar.Sala.ClaveSala, lugar.Retrasos!), cancelacion);
    }

    /// <summary>
    /// QX-21.2: la emergencia se queda en la sala elegida si está libre a esa hora; si no, pasa a
    /// otra sala disponible y sin cirugías, y no se retrasa nada. Solo sin ninguna sala libre se
    /// recorren cirugías de la sala elegida.
    /// </summary>
    private async Task<LugarCirugia> BuscarLugarAsync(
        DbTransaction transaccion, SalaDestino elegida, SolicitudPorProgramar solicitud, Intervalo horario, CancellationToken cancelacion)
    {
        var agenda = await cirugias.ConsultarAgendaSalaAsync(transaccion, elegida.Id, horario.Inicio, cancelacion);
        if (!agenda.Exists(c => horario.Traslapa(new Intervalo(c.InicioProgramado, c.FinProgramado))))
        {
            return new LugarCirugia(elegida, []);
        }

        var libre = await cirugias.BuscarSalaLibreAsync(transaccion, horario, cancelacion);
        return libre is not null
            ? new LugarCirugia(libre, [])
            : new LugarCirugia(elegida, await HacerLugarAsync(transaccion, new AgendaDeSala(elegida.Id, agenda), solicitud, horario, cancelacion));
    }

    /// <summary>
    /// QX-21.2 y QX-21.3: recorre las cirugías de menor prioridad que estorban a la emergencia, de la
    /// última a la primera para que ninguna choque en la sala mientras se mueven. null si la sala
    /// está ocupada por una cirugía que no se puede retrasar (QX-21.5).
    /// </summary>
    private async Task<List<RetrasoCirugia>?> HacerLugarAsync(
        DbTransaction transaccion, AgendaDeSala sala, SolicitudPorProgramar solicitud, Intervalo horario, CancellationToken cancelacion)
    {
        var agenda = sala.Cirugias;
        var compromisos = await cirugias.ConsultarCompromisosEquipoAsync(
            transaccion, sala.SalaId, agenda.ConvertAll(c => c.Id), horario.Inicio, cancelacion);
        var prioridad = ArbolPrioridad.Calcular(new DatosPrioridad(solicitud.TipoCirugia, solicitud.EdadPaciente, solicitud.PacienteEmbarazada));
        var retrasos = ReglasRetraso.Planear(horario, prioridad, agenda, compromisos);
        var ahora = hora.Ahora();
        foreach (var retraso in (retrasos ?? []).OrderByDescending(r => r.InicioProgramado))
        {
            await cirugias.RetrasarAsync(transaccion, retraso, ahora, cancelacion);
        }

        return retrasos;
    }

    /// <summary>QX-03.5 y QX-03.6: sangre si la cirugía la requiere, y siempre la cama de recuperación.</summary>
    private async Task<Resultado<CirugiaProgramadaResponse>> PedirAOtrosModulosAsync(
        DbTransaction transaccion, CirugiaPorConfirmar programada, CancellationToken cancelacion)
    {
        var (cirugia, solicitud, _, _) = programada;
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
        return Resultado<CirugiaProgramadaResponse>.Exito(ReglasProgramacion.ARespuesta(programada));
    }
}
