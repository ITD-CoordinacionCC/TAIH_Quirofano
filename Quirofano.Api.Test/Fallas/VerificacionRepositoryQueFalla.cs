using System.Data.Common;
using Quirofano.Api.Domain.Entidades;
using Quirofano.Api.Domain.POCOS;
using Quirofano.Api.Infraestructura.Repository;
using Quirofano.Api.Presenters.Interfaces;

namespace Quirofano.Api.Test.Fallas;

/// <summary>
/// Repositorio que falla a mitad del guardado de una verificación no apta: la verificación, sus
/// puntos y la suspensión ya se guardaron, pero el movimiento lanza una excepción.
/// </summary>
public sealed class VerificacionRepositoryQueFalla : IVerificacionRepository
{
    private readonly VerificacionRepository real = new();

    public Task<CirugiaParaVerificar?> ObtenerCirugiaAsync(
        DbConnection conexion, DbTransaction? transaccion, string folio, CancellationToken cancelacion) =>
        real.ObtenerCirugiaAsync(conexion, transaccion, folio, cancelacion);

    public Task AsignarEncargadoAsync(DbTransaction transaccion, long cirugiaId, string encargado, CancellationToken cancelacion) =>
        real.AsignarEncargadoAsync(transaccion, cirugiaId, encargado, cancelacion);

    public Task<(VerificacionPreoperatoria Verificacion, List<PuntoVerificacion> Puntos)?> ObtenerUltimaAsync(
        DbConnection conexion, long cirugiaId, CancellationToken cancelacion) =>
        real.ObtenerUltimaAsync(conexion, cirugiaId, cancelacion);

    public Task RegistrarAsync(
        DbTransaction transaccion, VerificacionPreoperatoria verificacion, List<PuntoVerificacion> puntos, CancellationToken cancelacion) =>
        real.RegistrarAsync(transaccion, verificacion, puntos, cancelacion);

    public Task CambiarEstadoAsync(DbTransaction transaccion, long cirugiaId, string estado, CancellationToken cancelacion) =>
        real.CambiarEstadoAsync(transaccion, cirugiaId, estado, cancelacion);

    public Task RegistrarMovimientoAsync(DbTransaction transaccion, MovimientoCirugia movimiento, CancellationToken cancelacion) =>
        throw new InvalidOperationException("Falla simulada a mitad del guardado.");
}
