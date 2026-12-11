using System.Data.Common;
using Quirofano.Api.Domain.Entidades;
using Quirofano.Api.Domain.POCOS;

namespace Quirofano.Api.Presenters.Interfaces;

public interface ICirugiasRepository : IRepository<Cirugia>
{
    /// <summary>Lee la solicitud y la bloquea hasta el final de la transacción; null si no existe.</summary>
    Task<SolicitudPorProgramar?> ObtenerSolicitudAsync(DbTransaction transaccion, string folioSolicitud, CancellationToken cancelacion);

    Task<long?> ObtenerSalaIdAsync(DbTransaction transaccion, string claveSala, CancellationToken cancelacion);

    /// <summary>Guarda la cirugía con su folio; regresa null si la sala ya está ocupada en ese horario (QX-03.3).</summary>
    Task<Cirugia?> InsertarAsync(DbTransaction transaccion, Cirugia cirugia, CancellationToken cancelacion);

    /// <summary>
    /// QX-21.2: las cirugías activas de la sala que terminan después de desde, con lo que decide su
    /// prioridad. Las bloquea hasta el final de la transacción.
    /// </summary>
    Task<List<CirugiaEnAgenda>> ConsultarAgendaSalaAsync(DbTransaction transaccion, long salaId, DateTime desde, CancellationToken cancelacion);

    /// <summary>QX-21.2: la primera sala disponible sin cirugías activas en el horario; null si no hay ninguna.</summary>
    Task<SalaDestino?> BuscarSalaLibreAsync(DbTransaction transaccion, Intervalo horario, CancellationToken cancelacion);

    /// <summary>
    /// QX-21.3: las cirugías activas de otras salas que terminan después de desde y en las que está
    /// alguien del equipo de cada cirugía de la lista.
    /// </summary>
    Task<List<CompromisoEquipo>> ConsultarCompromisosEquipoAsync(
        DbTransaction transaccion, long salaId, List<long> cirugiaIds, DateTime desde, CancellationToken cancelacion);

    /// <summary>Cambia el horario de la cirugía y registra el movimiento RETRASO, que el módulo de origen ve en REC-001 (QX-21.4).</summary>
    Task RetrasarAsync(DbTransaction transaccion, RetrasoCirugia retraso, DateTime fecha, CancellationToken cancelacion);

    /// <summary>Guarda los folios de Banco de Sangre y Piso y deja la solicitud como programada.</summary>
    Task ConfirmarAsync(DbTransaction transaccion, Cirugia cirugia, CancellationToken cancelacion);
}
