using System.Data.Common;
using MediatR;
using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Domain.Entidades;
using Quirofano.Api.Domain.POCOS;
using Quirofano.Api.Presenters.Interfaces;
using Quirofano.Api.Presenters.Resultados;

namespace Quirofano.Api.Presenters.Commands.RegistrarConsumo;

/// <summary>
/// Cada unidad de sangre se avisa a Banco de Sangre como TRANSFUNDIDA (ENV-009) y se guarda solo si
/// la recibe; la clave del consumo es el idOperacionOrigen. El material y los medicamentos solo se
/// registran aquí: Almacén descuenta al confirmar la salida y Farmacia no recibe consumos. Una
/// unidad de sangre se registra una vez.
/// </summary>
public sealed class RegistrarConsumoHandler(
    IConexiones conexiones,
    IConsumosRepository consumos,
    IEquipoQuirurgicoRepository equipo,
    IBancoSangreCliente bancoSangre,
    IHoraLocal hora)
    : IRequestHandler<RegistrarConsumoCommand, Resultado<ConsumoResponse>>
{
    public async Task<Resultado<ConsumoResponse>> Handle(RegistrarConsumoCommand command, CancellationToken cancelacion)
    {
        var errores = ReglasConsumos.Validar(command.Datos);
        if (errores.Count > 0)
        {
            return Resultado<ConsumoResponse>.Fallo(TipoFalla.Validacion, errores);
        }

        await using var conexion = await conexiones.AbrirEscrituraAsync(cancelacion);
        var cirugia = ReglasCirugiaSegura.FolioCabe(command.FolioCirugia)
            ? await consumos.ObtenerCirugiaAsync(conexion, command.FolioCirugia, cancelacion)
            : null;
        if (cirugia is null)
        {
            return ReglasCirugiaSegura.NoEncontrada<ConsumoResponse>(command.FolioCirugia);
        }

        var circulante = command.Datos.CirculanteUuid!.Value;
        var integrantes = await equipo.ConsultarAsync(conexion, null, cirugia.Id, cancelacion);
        var esCirculante = integrantes.Exists(i => i.PersonalUuid == circulante && i.Rol == RolesEquipo.Circulante);
        return ReglasConsumos.ValidarCirugia(cirugia, esCirculante, circulante)
            ?? await RegistrarAsync(conexion, cirugia, ReglasConsumos.Consumo(cirugia.Id, command.Datos, command.Usuario, hora.Ahora()), cancelacion);
    }

    private async Task<Resultado<ConsumoResponse>> RegistrarAsync(
        DbConnection conexion, CirugiaConPaciente cirugia, ConsumoCirugia consumo, CancellationToken cancelacion)
    {
        if (consumo.UnidadUid is { } unidad && await consumos.UnidadRegistradaAsync(conexion, unidad, cancelacion))
        {
            return ReglasConsumos.UnidadYaRegistrada(unidad);
        }

        var rechazo = consumo.Tipo == Consumos.Sangre ? await AvisarBancoSangreAsync(consumo, cancelacion) : null;
        if (rechazo is not null)
        {
            return rechazo;
        }

        return await consumos.InsertarAsync(conexion, consumo, cancelacion)
            ? Resultado<ConsumoResponse>.Exito(ReglasConsumos.ARespuesta(cirugia.Folio, consumo))
            : ReglasConsumos.UnidadYaRegistrada(consumo.UnidadUid!.Value);
    }

    private async Task<Resultado<ConsumoResponse>?> AvisarBancoSangreAsync(ConsumoCirugia consumo, CancellationToken cancelacion)
    {
        var aceptada = await bancoSangre.AvisarTransfusionAsync(
            new TransfusionSangre(consumo.FolioEntrega!, consumo.UnidadUid!.Value, consumo.Clave, hora.AhoraUtc()), cancelacion);
        return (aceptada.Respondio, aceptada.Valor) switch
        {
            (false, _) => ReglasCirugiaSegura.Falla<ConsumoResponse>(
                TipoFalla.ServicioExterno, CodigosError.BancoSangreNoDisponible, Mensajes.BancoSangreNoRecibioConsumo),
            (_, false) => ReglasCirugiaSegura.Falla<ConsumoResponse>(
                TipoFalla.Validacion, CodigosError.UnidadSangreRechazada, Mensajes.UnidadSangreRechazada, consumo.UnidadUid, consumo.FolioEntrega!),
            _ => null,
        };
    }
}
