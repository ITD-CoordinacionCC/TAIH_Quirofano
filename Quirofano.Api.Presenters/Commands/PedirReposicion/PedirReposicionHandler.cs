using System.Data.Common;
using MediatR;
using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Domain.Entidades;
using Quirofano.Api.Presenters.Interfaces;
using Quirofano.Api.Presenters.Resultados;

namespace Quirofano.Api.Presenters.Commands.PedirReposicion;

/// <summary>
/// Guarda el pedido con su borradorId y después lo manda a Almacén (ENV-011). Si Almacén no lo
/// confirma, queda pendiente, y el mismo pedido se reintenta con ese borradorId para que no se
/// duplique. Al confirmarlo se guardan su id y su folio; si rechaza los datos, queda marcado como
/// rechazado y ya no se reintenta.
/// </summary>
public sealed class PedirReposicionHandler(
    IConexiones conexiones, IRequisicionesRepository requisiciones, IAlmacenCliente almacen, IHoraLocal hora)
    : IRequestHandler<PedirReposicionCommand, Resultado<RequisicionResponse>>
{
    public async Task<Resultado<RequisicionResponse>> Handle(PedirReposicionCommand command, CancellationToken cancelacion)
    {
        var errores = ReglasRequisicion.Validar(command.Datos);
        if (errores.Count > 0)
        {
            return Resultado<RequisicionResponse>.Fallo(TipoFalla.Validacion, errores);
        }

        await using var conexion = await conexiones.AbrirEscrituraAsync(cancelacion);
        var pendientes = await requisiciones.ConsultarPendientesAsync(conexion, command.Datos.SolicitanteUuid!.Value, cancelacion);
        var pedido = pendientes.Find(p => ReglasRequisicion.EsElMismo(p, command.Datos))
            ?? await GuardarBorradorAsync(conexion, command, cancelacion);
        var respuesta = await almacen.PedirReposicionAsync(ReglasRequisicion.Solicitud(pedido), cancelacion);
        if (!respuesta.Respondio)
        {
            return ReglasCirugiaSegura.Falla<RequisicionResponse>(
                TipoFalla.ServicioExterno, CodigosError.AlmacenNoDisponible, Mensajes.AlmacenNoRecibioRequisicion);
        }

        var (recibida, detalle) = respuesta.Valor!;
        if (recibida is null)
        {
            await requisiciones.RechazarAsync(conexion, pedido.Id, cancelacion);
            return ReglasCirugiaSegura.Falla<RequisicionResponse>(
                TipoFalla.Validacion, CodigosError.PedidoRechazadoPorAlmacen, "{0}", detalle ?? Mensajes.AlmacenRechazoRequisicion);
        }

        await requisiciones.ConfirmarAsync(conexion, pedido.Id, recibida, cancelacion);
        return Resultado<RequisicionResponse>.Exito(ReglasRequisicion.ARespuesta(pedido, recibida.Folio));
    }

    private async Task<RequisicionAlmacen> GuardarBorradorAsync(
        DbConnection conexion, PedirReposicionCommand command, CancellationToken cancelacion)
    {
        var borrador = ReglasRequisicion.Borrador(command.Datos, command.Usuario, hora.Ahora());
        await using var transaccion = await conexion.BeginTransactionAsync(cancelacion);
        borrador.Id = await requisiciones.InsertarAsync(transaccion, borrador, cancelacion);
        await requisiciones.InsertarArticulosAsync(transaccion, borrador.Id, borrador.Articulos, cancelacion);
        await transaccion.CommitAsync(cancelacion);
        return borrador;
    }
}
