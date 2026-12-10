using System.Data.Common;
using Quirofano.Api.Domain.Entidades;
using Quirofano.Api.Domain.POCOS;

namespace Quirofano.Api.Presenters.Interfaces;

public interface ISalasRepository : IRepository<Sala>
{
    /// <summary>Guarda la sala; regresa null si ya existe una con la misma clave.</summary>
    Task<Sala?> RegistrarAsync(DbConnection conexion, Sala sala, CancellationToken cancelacion);

    Task<List<Sala>> ConsultarAsync(DbConnection conexion, CancellationToken cancelacion);

    /// <summary>Cambia el estado; regresa null si la sala no existe.</summary>
    Task<Sala?> CambiarEstadoAsync(DbConnection conexion, string claveSala, string estado, CancellationToken cancelacion);

    /// <summary>
    /// Busca la cirugía que se hace en la sala con la persona en su equipo; regresa null si la
    /// sala no existe.
    /// </summary>
    Task<AccesoSala?> ConsultarAccesoAsync(
        DbConnection conexion, string claveSala, Guid personalUuid, CancellationToken cancelacion);
}
