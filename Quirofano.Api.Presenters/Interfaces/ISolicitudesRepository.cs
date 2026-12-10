using System.Data.Common;
using Quirofano.Api.Domain.Entidades;
using Quirofano.Api.Domain.POCOS;

namespace Quirofano.Api.Presenters.Interfaces;

public interface ISolicitudesRepository : IRepository<SolicitudCirugia>
{
    Task<long?> ObtenerProcedimientoIdAsync(DbTransaction transaccion, string claveProcedimiento, CancellationToken cancelacion);

    /// <summary>
    /// Guarda la solicitud con su folio; regresa null si ya existe una con el mismo módulo y
    /// claveOrigen (REC-005).
    /// </summary>
    Task<SolicitudCirugia?> InsertarAsync(DbTransaction transaccion, SolicitudCirugia solicitud, CancellationToken cancelacion);

    Task<SolicitudCirugia> ObtenerPorOrigenAsync(
        DbTransaction transaccion, string moduloOrigen, Guid claveOrigen, CancellationToken cancelacion);

    Task GuardarSangreEstabilizacionAsync(
        DbTransaction transaccion, long solicitudId, List<SangreEstabilizacion> sangre, CancellationToken cancelacion);

    /// <summary>Las otras solicitudes activas del paciente (QX-02.2).</summary>
    Task<List<SolicitudCirugia>> ConsultarEmpalmesAsync(
        DbTransaction transaccion, Guid pacienteUuid, long solicitudId, CancellationToken cancelacion);

    Task<List<SolicitudCirugia>> ConsultarPendientesAsync(DbConnection conexion, CancellationToken cancelacion);

    /// <summary>Rechaza la solicitud si está pendiente; regresa null si no existe o ya no está pendiente.</summary>
    Task<SolicitudCirugia?> RechazarAsync(DbConnection conexion, string folio, string motivo, CancellationToken cancelacion);

    Task<SolicitudCirugia?> ObtenerPorFolioAsync(DbConnection conexion, string folio, CancellationToken cancelacion);

    /// <summary>La solicitud con su cirugía, solo si la mandó alguno de los módulos indicados; null si no.</summary>
    Task<EstadoSolicitud?> ConsultarEstadoAsync(
        DbConnection conexion, string folio, List<string> modulosOrigen, CancellationToken cancelacion);
}
