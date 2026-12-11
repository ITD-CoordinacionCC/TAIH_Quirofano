using System.Data.Common;
using Quirofano.Api.Domain.Entidades;
using Quirofano.Api.Domain.POCOS;

namespace Quirofano.Api.Presenters.Interfaces;

public interface IIncidenciasRepository : IRepository<Incidencia>
{
    /// <summary>La cirugía con su paciente; null si no existe.</summary>
    Task<CirugiaConPaciente?> ObtenerCirugiaAsync(DbConnection conexion, string folio, CancellationToken cancelacion);

    /// <summary>
    /// Reserva el siguiente número de incidencia de la cirugía. Se confirma de inmediato y no se
    /// reutiliza aunque la incidencia no se guarde.
    /// </summary>
    Task<int> ReservarNumeroAsync(DbConnection conexion, long cirugiaId, CancellationToken cancelacion);

    Task InsertarAsync(DbConnection conexion, Incidencia incidencia, CancellationToken cancelacion);
}
