using System.Data.Common;
using Quirofano.Api.Domain.Entidades;
using Quirofano.Api.Domain.POCOS;

namespace Quirofano.Api.Presenters.Interfaces;

public interface IBitacoraRepository : IRepository<AccionBitacora>
{
    /// <summary>La sala, bloqueada hasta el fin de la transacción; null si no existe.</summary>
    Task<SalaBitacora?> ObtenerSalaAsync(DbTransaction transaccion, string claveSala, CancellationToken cancelacion);

    Task CambiarEstadoSalaAsync(DbTransaction transaccion, long salaId, string estado, CancellationToken cancelacion);

    /// <summary>La pieza de equipo, bloqueada hasta el fin de la transacción; null si nunca entró a la bitácora.</summary>
    Task<EquipoMedico?> ObtenerEquipoAsync(DbTransaction transaccion, string numeroInventario, CancellationToken cancelacion);

    /// <summary>Registra la pieza la primera vez, o cambia su estado; regresa su id.</summary>
    Task<long> GuardarEquipoAsync(DbTransaction transaccion, EquipoMedico equipo, CancellationToken cancelacion);

    Task InsertarAsync(DbTransaction transaccion, AccionBitacora accion, CancellationToken cancelacion);

    /// <summary>Las acciones registradas ese día, de la sala, el equipo (inventario o clave de artículo) y el tipo si se piden, en orden.</summary>
    Task<List<AccionBitacoraRegistrada>> ConsultarAsync(DbConnection conexion, FiltroBitacora filtro, CancellationToken cancelacion);
}
