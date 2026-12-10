using System.Data.Common;
using Quirofano.Api.Domain.Entidades;
using Quirofano.Api.Domain.POCOS;

namespace Quirofano.Api.Presenters.Interfaces;

public interface IVerificacionRepository : IRepository<VerificacionPreoperatoria>
{
    /// <summary>
    /// La cirugía con el paciente y la sangre de su solicitud; con transacción la bloquea hasta el
    /// final de ella. Regresa null si no existe.
    /// </summary>
    Task<CirugiaParaVerificar?> ObtenerCirugiaAsync(
        DbConnection conexion, DbTransaction? transaccion, string folio, CancellationToken cancelacion);

    Task AsignarEncargadoAsync(DbTransaction transaccion, long cirugiaId, string encargado, CancellationToken cancelacion);

    /// <summary>La última verificación registrada de la cirugía, con sus puntos; null si no hay.</summary>
    Task<(VerificacionPreoperatoria Verificacion, List<PuntoVerificacion> Puntos)?> ObtenerUltimaAsync(
        DbConnection conexion, long cirugiaId, CancellationToken cancelacion);

    Task RegistrarAsync(
        DbTransaction transaccion, VerificacionPreoperatoria verificacion, List<PuntoVerificacion> puntos, CancellationToken cancelacion);

    Task CambiarEstadoAsync(DbTransaction transaccion, long cirugiaId, string estado, CancellationToken cancelacion);

    Task RegistrarMovimientoAsync(DbTransaction transaccion, MovimientoCirugia movimiento, CancellationToken cancelacion);
}
