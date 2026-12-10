using System.Data.Common;
using Quirofano.Api.Domain.Entidades;
using Quirofano.Api.Domain.POCOS;

namespace Quirofano.Api.Presenters.Interfaces;

public interface IEquipoQuirurgicoRepository : IRepository<EquipoQuirurgico>
{
    /// <summary>El equipo de la cirugía, en el orden en que se asignó.</summary>
    Task<List<EquipoQuirurgico>> ConsultarAsync(
        DbConnection conexion, DbTransaction? transaccion, long cirugiaId, CancellationToken cancelacion);

    /// <summary>
    /// Bloquea a la persona hasta el final de la transacción, para que dos asignaciones suyas a
    /// cirugías distintas no se revisen a la vez (QX-05.3).
    /// </summary>
    Task BloquearPersonaAsync(DbTransaction transaccion, Guid personalUuid, CancellationToken cancelacion);

    /// <summary>
    /// Otra cirugía activa en la que ya está la persona y cuyo horario se empalma con el de esta;
    /// null si está disponible.
    /// </summary>
    Task<EmpalmePersonal?> BuscarEmpalmeAsync(
        DbTransaction transaccion, long cirugiaId, Guid personalUuid, CancellationToken cancelacion);

    Task InsertarAsync(DbTransaction transaccion, EquipoQuirurgico integrante, CancellationToken cancelacion);
}
