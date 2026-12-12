using System.Data.Common;
using MediatR;
using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Domain.dtos.requests;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Domain.Entidades;
using Quirofano.Api.Presenters.Interfaces;
using Quirofano.Api.Presenters.Resultados;

namespace Quirofano.Api.Presenters.Commands.RegistrarAccionBitacora;

/// <summary>
/// Valida el artículo con Almacén (ENV-013) antes de abrir la transacción; después bloquea la sala
/// o el equipo, revisa que su estado admita la acción, lo cambia y guarda la acción, todo en la
/// misma transacción (QX-15.1, QX-15.2, QX-15.4 y QX-15.5).
/// </summary>
public sealed class RegistrarAccionBitacoraHandler(
    IConexiones conexiones, IBitacoraRepository bitacora, IAlmacenCliente almacen, IHoraLocal hora)
    : IRequestHandler<RegistrarAccionBitacoraCommand, Resultado<AccionBitacoraResponse>>
{
    public async Task<Resultado<AccionBitacoraResponse>> Handle(RegistrarAccionBitacoraCommand command, CancellationToken cancelacion)
    {
        var errores = ReglasBitacora.Validar(command.Datos);
        if (errores.Count > 0)
        {
            return Resultado<AccionBitacoraResponse>.Fallo(TipoFalla.Validacion, errores);
        }

        var accion = ReglasBitacora.Accion(command.Datos, command.Usuario, hora.Ahora());
        var rechazo = ReglasBitacora.ValidarRol(command.Roles, accion.Tipo) ?? await ValidarArticuloAsync(accion, cancelacion);
        return rechazo ?? await GuardarAsync(command.Datos, accion, cancelacion);
    }

    private async Task<Resultado<AccionBitacoraResponse>?> ValidarArticuloAsync(AccionBitacora accion, CancellationToken cancelacion) =>
        accion.ClaveArticulo is { } clave
            ? ReglasBitacora.ValidarArticulo(await almacen.ConsultarArticuloAsync(clave, cancelacion), clave, accion.Tipo)
            : null;

    private async Task<Resultado<AccionBitacoraResponse>> GuardarAsync(
        RegistrarAccionBitacoraRequest datos, AccionBitacora accion, CancellationToken cancelacion)
    {
        await using var conexion = await conexiones.AbrirEscrituraAsync(cancelacion);
        await using var transaccion = await conexion.BeginTransactionAsync(cancelacion);
        var (aplicada, rechazo) = accion.Tipo switch
        {
            _ when Bitacora.DeSala.Contains(accion.Tipo) => await AplicarEnSalaAsync(transaccion, datos.ClaveSala!.Trim(), accion, cancelacion),
            _ when Bitacora.DeEquipo.Contains(accion.Tipo) => await AplicarEnEquipoAsync(transaccion, datos.NumeroInventario!, accion, cancelacion),
            _ => (accion, null),
        };
        if (rechazo is not null)
        {
            return rechazo;
        }

        await bitacora.InsertarAsync(transaccion, aplicada, cancelacion);
        await transaccion.CommitAsync(cancelacion);
        var claveSala = aplicada.SalaId is null ? null : datos.ClaveSala!.Trim();
        var inventario = aplicada.EquipoId is null ? null : datos.NumeroInventario;
        return Resultado<AccionBitacoraResponse>.Exito(ReglasBitacora.ARespuesta(aplicada, claveSala, inventario));
    }

    private async Task<(AccionBitacora Accion, Resultado<AccionBitacoraResponse>? Rechazo)> AplicarEnSalaAsync(
        DbTransaction transaccion, string claveSala, AccionBitacora accion, CancellationToken cancelacion)
    {
        var sala = await bitacora.ObtenerSalaAsync(transaccion, claveSala, cancelacion);
        if (sala is null)
        {
            return (accion, Resultado<AccionBitacoraResponse>.Fallo(TipoFalla.NoEncontrado, [ReglasSala.SalaNoEncontrada(claveSala)]));
        }

        var (nuevo, rechazo) = ReglasBitacora.TransicionSala(claveSala, sala.Estado, accion.Tipo);
        if (nuevo is not null)
        {
            await bitacora.CambiarEstadoSalaAsync(transaccion, sala.Id, nuevo, cancelacion);
        }

        return (accion with { SalaId = sala.Id, EstadoResultante = nuevo }, rechazo);
    }

    private async Task<(AccionBitacora Accion, Resultado<AccionBitacoraResponse>? Rechazo)> AplicarEnEquipoAsync(
        DbTransaction transaccion, string numeroInventario, AccionBitacora accion, CancellationToken cancelacion)
    {
        var equipo = await bitacora.ObtenerEquipoAsync(transaccion, numeroInventario, cancelacion);
        var (nuevo, rechazo) = ReglasBitacora.TransicionEquipo(equipo, numeroInventario, accion.ClaveArticulo!, accion.Tipo);
        if (rechazo is not null)
        {
            return (accion, rechazo);
        }

        var equipoId = await bitacora.GuardarEquipoAsync(
            transaccion, new EquipoMedico { NumeroInventario = numeroInventario, ClaveArticulo = accion.ClaveArticulo!, Estado = nuevo! }, cancelacion);
        return (accion with { EquipoId = equipoId, EstadoResultante = nuevo }, null);
    }
}
