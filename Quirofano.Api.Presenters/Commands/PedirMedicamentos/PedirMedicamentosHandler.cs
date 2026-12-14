using System.Data.Common;
using MediatR;
using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Domain.Entidades;
using Quirofano.Api.Domain.POCOS;
using Quirofano.Api.Presenters.Interfaces;
using Quirofano.Api.Presenters.Resultados;

namespace Quirofano.Api.Presenters.Commands.PedirMedicamentos;

/// <summary>
/// Manda el pedido a Farmacia (ENV-010) con un folioReferencia nuevo y, si lo recibe, guarda el
/// pedido y sus medicamentos con el folio del despacho en una transacción. Si no lo recibe o
/// rechaza los datos, no se guarda.
/// </summary>
public sealed class PedirMedicamentosHandler(
    IConexiones conexiones, IDespachosRepository despachos, IEquipoQuirurgicoRepository equipo, IFarmaciaCliente farmacia, IHoraLocal hora)
    : IRequestHandler<PedirMedicamentosCommand, Resultado<DespachoFarmaciaResponse>>
{
    public async Task<Resultado<DespachoFarmaciaResponse>> Handle(PedirMedicamentosCommand command, CancellationToken cancelacion)
    {
        var errores = ReglasMedicamentos.Validar(command.Datos);
        if (errores.Count > 0)
        {
            return Resultado<DespachoFarmaciaResponse>.Fallo(TipoFalla.Validacion, errores);
        }

        await using var conexion = await conexiones.AbrirEscrituraAsync(cancelacion);
        var cirugia = ReglasCirugiaSegura.FolioCabe(command.FolioCirugia)
            ? await despachos.ObtenerCirugiaAsync(conexion, command.FolioCirugia, cancelacion)
            : null;
        if (cirugia is null)
        {
            return ReglasCirugiaSegura.NoEncontrada<DespachoFarmaciaResponse>(command.FolioCirugia);
        }

        var anestesiologo = command.Datos.AnestesiologoUuid!.Value;
        var integrantes = await equipo.ConsultarAsync(conexion, null, cirugia.Id, cancelacion);
        var esAnestesiologo = integrantes.Exists(i => i.PersonalUuid == anestesiologo && i.Rol == RolesEquipo.Anestesiologo);
        return ReglasMedicamentos.ValidarCirugia(cirugia, esAnestesiologo, anestesiologo)
            ?? await PedirAsync(conexion, cirugia, command, cancelacion);
    }

    private async Task<Resultado<DespachoFarmaciaResponse>> PedirAsync(
        DbConnection conexion, CirugiaParaDespacho cirugia, PedirMedicamentosCommand command, CancellationToken cancelacion)
    {
        var ahora = hora.Ahora();
        var numero = await despachos.SiguienteNumeroAsync(conexion, cancelacion);
        var pedido = ReglasMedicamentos.ParaFarmacia(cirugia, command.Datos, numero, ahora);
        var respuesta = await farmacia.PedirKitAsync(pedido, cancelacion);
        if (!respuesta.Respondio)
        {
            return ReglasCirugiaSegura.Falla<DespachoFarmaciaResponse>(
                TipoFalla.ServicioExterno, CodigosError.FarmaciaNoDisponible, Mensajes.FarmaciaNoRecibio);
        }

        var (recibido, detalle) = respuesta.Valor!;
        if (recibido is null)
        {
            return ReglasCirugiaSegura.Falla<DespachoFarmaciaResponse>(
                TipoFalla.Validacion, CodigosError.PedidoRechazadoPorFarmacia, "{0}", detalle ?? Mensajes.FarmaciaRechazoPedido);
        }

        var despacho = new DespachoFarmacia
        {
            Clave = Guid.CreateVersion7(),
            CirugiaId = cirugia.Id,
            FolioReferencia = pedido.FolioReferencia,
            FolioDespacho = recibido.FolioDespacho,
            EstadoFarmacia = recibido.Estado,
            AnestesiologoUuid = pedido.PersonalUuid,
            AlergiasValidadas = pedido.AlergiasValidadas,
            Responsable = command.Usuario,
            SolicitadoEn = ahora,
            Medicamentos = pedido.Medicamentos.ConvertAll(m => new MedicamentoDespacho
            {
                ClaveMedicamento = m.ClaveMedicamento, Dosis = m.Dosis, ViaAdministracion = m.ViaAdministracion, Cantidad = m.Cantidad,
            }),
        };
        await using var transaccion = await conexion.BeginTransactionAsync(cancelacion);
        var id = await despachos.InsertarAsync(transaccion, despacho, cancelacion);
        await despachos.InsertarMedicamentosAsync(transaccion, id, despacho.Medicamentos, cancelacion);
        await transaccion.CommitAsync(cancelacion);
        return Resultado<DespachoFarmaciaResponse>.Exito(ReglasMedicamentos.ARespuesta(cirugia.Folio, despacho));
    }
}
