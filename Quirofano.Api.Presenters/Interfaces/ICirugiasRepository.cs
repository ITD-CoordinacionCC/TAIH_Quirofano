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

    /// <summary>Guarda los folios de Banco de Sangre y Piso y deja la solicitud como programada.</summary>
    Task ConfirmarAsync(DbTransaction transaccion, Cirugia cirugia, CancellationToken cancelacion);
}
