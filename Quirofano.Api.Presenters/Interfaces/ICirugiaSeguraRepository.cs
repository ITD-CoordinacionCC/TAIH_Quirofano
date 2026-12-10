using System.Data.Common;
using Quirofano.Api.Domain.Entidades;
using Quirofano.Api.Domain.POCOS;

namespace Quirofano.Api.Presenters.Interfaces;

public interface ICirugiaSeguraRepository : IRepository<FaseCirugiaSegura>
{
    /// <summary>
    /// Lee la cirugía; con transacción la bloquea hasta el final de ella, para que dos registros
    /// de la misma cirugía no avancen a la vez. Regresa null si no existe.
    /// </summary>
    Task<CirugiaEnQuirofano?> ObtenerCirugiaAsync(DbConnection conexion, DbTransaction? transaccion, string folio, CancellationToken cancelacion);

    Task<List<FaseCirugiaSegura>> ConsultarFasesAsync(
        DbConnection conexion, DbTransaction? transaccion, long cirugiaId, CancellationToken cancelacion);

    Task<ConteoQuirurgico?> ObtenerConteoAsync(
        DbConnection conexion, DbTransaction? transaccion, long cirugiaId, CancellationToken cancelacion);

    Task RegistrarFaseAsync(DbTransaction transaccion, FaseCirugiaSegura fase, CancellationToken cancelacion);

    /// <summary>Guarda el conteo; un recuento reemplaza al anterior.</summary>
    Task GuardarConteoAsync(DbTransaction transaccion, ConteoQuirurgico conteo, CancellationToken cancelacion);

    Task CambiarEstadoAsync(DbTransaction transaccion, long cirugiaId, string estado, CancellationToken cancelacion);
}
