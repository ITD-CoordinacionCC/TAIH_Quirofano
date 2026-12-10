using System.Data.Common;
using Quirofano.Api.Domain.Entidades;
using Quirofano.Api.Domain.POCOS;
using Quirofano.Api.Infraestructura.Repository;
using Quirofano.Api.Presenters.Interfaces;

namespace Quirofano.Api.Test.Fallas;

/// <summary>
/// Repositorio que falla a mitad del guardado: guarda la solicitud y la primera sangre de
/// estabilización y después lanza una excepción. Sirve para probar el rollback.
/// </summary>
public sealed class SolicitudesRepositoryQueFalla : ISolicitudesRepository
{
    private readonly SolicitudesRepository real = new();

    public Task<long?> ObtenerProcedimientoIdAsync(DbTransaction transaccion, string claveProcedimiento, CancellationToken cancelacion) =>
        real.ObtenerProcedimientoIdAsync(transaccion, claveProcedimiento, cancelacion);

    public Task<SolicitudCirugia?> InsertarAsync(DbTransaction transaccion, SolicitudCirugia solicitud, CancellationToken cancelacion) =>
        real.InsertarAsync(transaccion, solicitud, cancelacion);

    public Task<SolicitudCirugia> ObtenerPorOrigenAsync(
        DbTransaction transaccion, string moduloOrigen, Guid claveOrigen, CancellationToken cancelacion) =>
        real.ObtenerPorOrigenAsync(transaccion, moduloOrigen, claveOrigen, cancelacion);

    public async Task GuardarSangreEstabilizacionAsync(
        DbTransaction transaccion, long solicitudId, List<SangreEstabilizacion> sangre, CancellationToken cancelacion)
    {
        await real.GuardarSangreEstabilizacionAsync(transaccion, solicitudId, sangre.GetRange(0, 1), cancelacion);
        throw new InvalidOperationException("Falla simulada a mitad del guardado.");
    }

    public Task<List<SolicitudCirugia>> ConsultarEmpalmesAsync(
        DbTransaction transaccion, Guid pacienteUuid, long solicitudId, CancellationToken cancelacion) =>
        real.ConsultarEmpalmesAsync(transaccion, pacienteUuid, solicitudId, cancelacion);

    public Task<List<SolicitudCirugia>> ConsultarPendientesAsync(DbConnection conexion, CancellationToken cancelacion) =>
        real.ConsultarPendientesAsync(conexion, cancelacion);

    public Task<SolicitudCirugia?> RechazarAsync(DbConnection conexion, string folio, string motivo, CancellationToken cancelacion) =>
        real.RechazarAsync(conexion, folio, motivo, cancelacion);

    public Task<SolicitudCirugia?> ObtenerPorFolioAsync(DbConnection conexion, string folio, CancellationToken cancelacion) =>
        real.ObtenerPorFolioAsync(conexion, folio, cancelacion);

    public Task<EstadoSolicitud?> ConsultarEstadoAsync(
        DbConnection conexion, string folio, List<string> modulosOrigen, CancellationToken cancelacion) =>
        real.ConsultarEstadoAsync(conexion, folio, modulosOrigen, cancelacion);
}
