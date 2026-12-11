using MediatR;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Presenters.Interfaces;
using Quirofano.Api.Presenters.Resultados;

namespace Quirofano.Api.Presenters.Commands.PedirReposicion;

/// <summary>
/// Manda la requisición a Almacén (ENV-011) con una claveOrigen nueva y, si la recibe, guarda el
/// pedido y sus artículos con su folio en una transacción. Si Almacén no la recibe, no se guarda.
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

        var enviada = ReglasRequisicion.ParaAlmacen(Guid.CreateVersion7(), command.Datos);
        var respuesta = await almacen.PedirReposicionAsync(enviada, cancelacion);
        var rechazo = ReglasRequisicion.ValidarRespuesta(respuesta);
        if (rechazo is not null)
        {
            return rechazo;
        }

        var requisicion = ReglasRequisicion.Requisicion(enviada, respuesta.Valor!, command.Usuario, hora.Ahora());
        await using var conexion = await conexiones.AbrirEscrituraAsync(cancelacion);
        await using var transaccion = await conexion.BeginTransactionAsync(cancelacion);
        var id = await requisiciones.InsertarAsync(transaccion, requisicion, cancelacion);
        await requisiciones.InsertarArticulosAsync(transaccion, id, requisicion.Articulos, cancelacion);
        await transaccion.CommitAsync(cancelacion);
        return Resultado<RequisicionResponse>.Exito(ReglasRequisicion.ARespuesta(requisicion));
    }
}
