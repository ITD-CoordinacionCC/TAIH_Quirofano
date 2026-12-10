using MediatR;
using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Domain.Entidades;
using Quirofano.Api.Domain.POCOS;
using Quirofano.Api.Presenters.Interfaces;
using Quirofano.Api.Presenters.Resultados;

namespace Quirofano.Api.Presenters.Commands.PedirSangre;

/// <summary>
/// Pide a Banco de Sangre un adicional sobre la reserva de la cirugía (ENV-008) y, si lo recibe,
/// guarda el pedido con su folio. La clave del pedido es su uidSolicitudOrigen, y después su
/// uidCancelacionOrigen si la cirugía se suspende o se cancela (QX-04).
/// </summary>
public sealed class PedirSangreHandler(
    IConexiones conexiones, ISangreTransoperatoriaRepository sangre, IBancoSangreCliente bancoSangre, IHoraLocal hora)
    : IRequestHandler<PedirSangreCommand, Resultado<PedidoSangreResponse>>
{
    public async Task<Resultado<PedidoSangreResponse>> Handle(PedirSangreCommand command, CancellationToken cancelacion)
    {
        var errores = ReglasSangre.Validar(command.Datos);
        if (errores.Count > 0)
        {
            return Resultado<PedidoSangreResponse>.Fallo(TipoFalla.Validacion, errores);
        }

        await using var conexion = await conexiones.AbrirEscrituraAsync(cancelacion);
        var cirugia = ReglasCirugiaSegura.FolioCabe(command.FolioCirugia)
            ? await sangre.ObtenerCirugiaAsync(conexion, command.FolioCirugia, cancelacion)
            : null;
        var rechazo = ReglasSangre.ValidarCirugia(cirugia, command.FolioCirugia);
        if (rechazo is not null)
        {
            return rechazo;
        }

        var clave = Guid.CreateVersion7();
        var componente = command.Datos.Componente!;
        var unidades = command.Datos.Unidades!.Value;
        var folio = await bancoSangre.PedirAdicionalAsync(
            cirugia!.FolioBancoSangre!, new PedidoAdicionalSangre(clave, componente, unidades, SangreTransoperatoria.Prioridad), cancelacion);
        if (!folio.Respondio)
        {
            return ReglasCirugiaSegura.Falla<PedidoSangreResponse>(
                TipoFalla.ServicioExterno, CodigosError.BancoSangreNoDisponible, Mensajes.BancoSangreNoRecibioPedido);
        }

        var pedido = new PedidoSangreAdicional
        {
            Clave = clave,
            CirugiaId = cirugia.Id,
            Componente = componente,
            Unidades = (short)unidades,
            FolioBancoSangre = folio.Valor!,
            Responsable = command.Usuario,
            SolicitadoEn = hora.Ahora(),
        };
        await sangre.InsertarAsync(conexion, pedido, cancelacion);
        return Resultado<PedidoSangreResponse>.Exito(ReglasSangre.ARespuesta(cirugia.Folio, pedido));
    }
}
