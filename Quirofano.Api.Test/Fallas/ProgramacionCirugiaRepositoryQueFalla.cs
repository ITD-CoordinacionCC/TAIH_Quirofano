using System.Data.Common;
using Quirofano.Api.Domain.Entidades;
using Quirofano.Api.Domain.POCOS;
using Quirofano.Api.Infraestructura.Repository;
using Quirofano.Api.Presenters.Interfaces;

namespace Quirofano.Api.Test.Fallas;

/// <summary>
/// Repositorio que falla a mitad del guardado (QX-04): la cirugía ya cambió de sala, horario o
/// estado, pero el movimiento o la cancelación de la solicitud lanzan una excepción.
/// </summary>
public sealed class ProgramacionCirugiaRepositoryQueFalla : IProgramacionCirugiaRepository
{
    private readonly ProgramacionCirugiaRepository real = new();

    public Task<CirugiaProgramada?> ObtenerAsync(DbConnection conexion, DbTransaction? transaccion, string folio, CancellationToken cancelacion) =>
        real.ObtenerAsync(conexion, transaccion, folio, cancelacion);

    public Task<List<FolioSangre>> ConsultarFoliosSangreAsync(DbConnection conexion, long cirugiaId, CancellationToken cancelacion) =>
        real.ConsultarFoliosSangreAsync(conexion, cirugiaId, cancelacion);

    public Task<bool> ReprogramarAsync(
        DbTransaction transaccion, long cirugiaId, long salaId, DateTime inicio, DateTime fin, CancellationToken cancelacion) =>
        real.ReprogramarAsync(transaccion, cirugiaId, salaId, inicio, fin, cancelacion);

    public Task CambiarEstadoAsync(DbTransaction transaccion, long cirugiaId, string estado, string? motivoCancelacion, CancellationToken cancelacion) =>
        real.CambiarEstadoAsync(transaccion, cirugiaId, estado, motivoCancelacion, cancelacion);

    public Task CancelarSolicitudAsync(DbTransaction transaccion, long solicitudId, CancellationToken cancelacion) =>
        throw new InvalidOperationException("Falla simulada a mitad del guardado.");

    public Task RegistrarMovimientoAsync(DbTransaction transaccion, MovimientoCirugia movimiento, CancellationToken cancelacion) =>
        throw new InvalidOperationException("Falla simulada a mitad del guardado.");
}
