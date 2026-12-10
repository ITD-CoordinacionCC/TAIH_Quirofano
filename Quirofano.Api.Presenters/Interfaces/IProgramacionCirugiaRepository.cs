using System.Data.Common;
using Quirofano.Api.Domain.Entidades;
using Quirofano.Api.Domain.POCOS;

namespace Quirofano.Api.Presenters.Interfaces;

/// <summary>Reprogramar, suspender o cancelar una cirugía (QX-04).</summary>
public interface IProgramacionCirugiaRepository : IRepository<MovimientoCirugia>
{
    /// <summary>La cirugía con su sala y su último movimiento; con transacción, la bloquea hasta el final. null si no existe.</summary>
    Task<CirugiaProgramada?> ObtenerAsync(DbConnection conexion, DbTransaction? transaccion, string folio, CancellationToken cancelacion);

    /// <summary>Folios de Banco de Sangre de la cirugía: su reserva y sus pedidos urgentes (QX-11).</summary>
    Task<List<FolioSangre>> ConsultarFoliosSangreAsync(DbConnection conexion, long cirugiaId, CancellationToken cancelacion);

    /// <summary>Cambia la sala y el horario; regresa false si la sala ya está ocupada en ese horario (QX-04.1).</summary>
    Task<bool> ReprogramarAsync(DbTransaction transaccion, long cirugiaId, long salaId, DateTime inicio, DateTime fin, CancellationToken cancelacion);

    /// <summary>motivoCancelacion va solo al cancelar.</summary>
    Task CambiarEstadoAsync(DbTransaction transaccion, long cirugiaId, string estado, string? motivoCancelacion, CancellationToken cancelacion);

    Task CancelarSolicitudAsync(DbTransaction transaccion, long solicitudId, CancellationToken cancelacion);

    Task RegistrarMovimientoAsync(DbTransaction transaccion, MovimientoCirugia movimiento, CancellationToken cancelacion);
}
