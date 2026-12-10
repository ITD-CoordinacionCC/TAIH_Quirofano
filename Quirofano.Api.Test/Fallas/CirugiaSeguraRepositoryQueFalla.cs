using System.Data.Common;
using Quirofano.Api.Domain.Entidades;
using Quirofano.Api.Domain.POCOS;
using Quirofano.Api.Infraestructura.Repository;
using Quirofano.Api.Presenters.Interfaces;

namespace Quirofano.Api.Test.Fallas;

/// <summary>
/// Repositorio que falla a mitad del registro de la pausa quirúrgica: la fase ya se insertó, pero
/// el cambio de la cirugía a en curso lanza una excepción.
/// </summary>
public sealed class CirugiaSeguraRepositoryQueFalla : ICirugiaSeguraRepository
{
    private readonly CirugiaSeguraRepository real = new();

    public Task<CirugiaEnQuirofano?> ObtenerCirugiaAsync(
        DbConnection conexion, DbTransaction? transaccion, string folio, CancellationToken cancelacion) =>
        real.ObtenerCirugiaAsync(conexion, transaccion, folio, cancelacion);

    public Task<List<FaseCirugiaSegura>> ConsultarFasesAsync(
        DbConnection conexion, DbTransaction? transaccion, long cirugiaId, CancellationToken cancelacion) =>
        real.ConsultarFasesAsync(conexion, transaccion, cirugiaId, cancelacion);

    public Task<ConteoQuirurgico?> ObtenerConteoAsync(
        DbConnection conexion, DbTransaction? transaccion, long cirugiaId, CancellationToken cancelacion) =>
        real.ObtenerConteoAsync(conexion, transaccion, cirugiaId, cancelacion);

    public Task RegistrarFaseAsync(DbTransaction transaccion, FaseCirugiaSegura fase, CancellationToken cancelacion) =>
        real.RegistrarFaseAsync(transaccion, fase, cancelacion);

    public Task GuardarConteoAsync(DbTransaction transaccion, ConteoQuirurgico conteo, CancellationToken cancelacion) =>
        real.GuardarConteoAsync(transaccion, conteo, cancelacion);

    public Task CambiarEstadoAsync(DbTransaction transaccion, long cirugiaId, string estado, CancellationToken cancelacion) =>
        throw new InvalidOperationException("Falla simulada a mitad del guardado.");
}
