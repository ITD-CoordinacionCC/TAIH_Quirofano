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
/// Avisa a quien maneja el consumo y, si lo recibe, lo guarda: el material a Almacén (ENV-012), con
/// el folio que da; cada unidad de sangre a Banco de Sangre como TRANSFUNDIDA (ENV-009). Los
/// medicamentos solo se registran aquí, porque Farmacia no recibe consumos. La clave del consumo es
/// la claveOrigen o el idOperacionOrigen. Una unidad de sangre se registra una vez.
/// </summary>
public sealed class RegistrarConsumoHandler(
    IConexiones conexiones,
    IConsumosRepository consumos,
    IEquipoQuirurgicoRepository equipo,
    IAlmacenCliente almacen,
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

        var avisado = consumo.Tipo switch
        {
            Consumos.Material => await AvisarAlmacenAsync(cirugia, consumo, cancelacion),
            Consumos.Sangre => await AvisarBancoSangreAsync(consumo, cancelacion),
            _ => (consumo, null),
        };
        if (avisado.Rechazo is not null)
        {
            return avisado.Rechazo;
        }

        return await consumos.InsertarAsync(conexion, avisado.Consumo, cancelacion)
            ? Resultado<ConsumoResponse>.Exito(ReglasConsumos.ARespuesta(cirugia.Folio, avisado.Consumo))
            : ReglasConsumos.UnidadYaRegistrada(consumo.UnidadUid!.Value);
    }

    private async Task<(ConsumoCirugia Consumo, Resultado<ConsumoResponse>? Rechazo)> AvisarAlmacenAsync(
        CirugiaConPaciente cirugia, ConsumoCirugia consumo, CancellationToken cancelacion)
    {
        var folio = await almacen.AvisarConsumoAsync(
            new ConsumoAlmacen(consumo.Clave, cirugia.Folio, consumo.ClaveArticulo!, consumo.Cantidad), cancelacion);
        return (folio.Respondio, folio.Valor) switch
        {
            (false, _) => (consumo, ReglasCirugiaSegura.Falla<ConsumoResponse>(
                TipoFalla.ServicioExterno, CodigosError.AlmacenNoDisponible, Mensajes.AlmacenNoRecibioConsumo)),
            (_, null) => (consumo, ReglasCirugiaSegura.Falla<ConsumoResponse>(
                TipoFalla.NoEncontrado, CodigosError.ArticuloNoEncontrado, Mensajes.ArticuloNoEncontrado, consumo.ClaveArticulo!)),
            _ => (ReglasConsumos.ConFolioAlmacen(consumo, folio.Valor), null),
        };
    }

    private async Task<(ConsumoCirugia Consumo, Resultado<ConsumoResponse>? Rechazo)> AvisarBancoSangreAsync(
        ConsumoCirugia consumo, CancellationToken cancelacion)
    {
        var aceptada = await bancoSangre.AvisarTransfusionAsync(
            new TransfusionSangre(consumo.FolioEntrega!, consumo.UnidadUid!.Value, consumo.Clave, hora.AhoraUtc()), cancelacion);
        return (aceptada.Respondio, aceptada.Valor) switch
        {
            (false, _) => (consumo, ReglasCirugiaSegura.Falla<ConsumoResponse>(
                TipoFalla.ServicioExterno, CodigosError.BancoSangreNoDisponible, Mensajes.BancoSangreNoRecibioConsumo)),
            (_, false) => (consumo, ReglasCirugiaSegura.Falla<ConsumoResponse>(
                TipoFalla.Validacion, CodigosError.UnidadSangreRechazada, Mensajes.UnidadSangreRechazada, consumo.UnidadUid, consumo.FolioEntrega!)),
            _ => (consumo, null),
        };
    }
}
