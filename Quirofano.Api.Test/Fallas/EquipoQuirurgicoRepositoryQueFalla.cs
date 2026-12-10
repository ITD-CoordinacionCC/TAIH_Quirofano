using System.Data.Common;
using Quirofano.Api.Domain.Entidades;
using Quirofano.Api.Domain.POCOS;
using Quirofano.Api.Infraestructura.Repository;
using Quirofano.Api.Presenters.Interfaces;

namespace Quirofano.Api.Test.Fallas;

/// <summary>
/// Repositorio que falla a mitad de la asignación: Trabajo Social ya validó a la persona y el
/// integrante ya se insertó, pero después se lanza una excepción antes del commit.
/// </summary>
public sealed class EquipoQuirurgicoRepositoryQueFalla : IEquipoQuirurgicoRepository
{
    private readonly EquipoQuirurgicoRepository real = new();

    public Task<List<EquipoQuirurgico>> ConsultarAsync(
        DbConnection conexion, DbTransaction? transaccion, long cirugiaId, CancellationToken cancelacion) =>
        real.ConsultarAsync(conexion, transaccion, cirugiaId, cancelacion);

    public Task BloquearPersonaAsync(DbTransaction transaccion, Guid personalUuid, CancellationToken cancelacion) =>
        real.BloquearPersonaAsync(transaccion, personalUuid, cancelacion);

    public Task<EmpalmePersonal?> BuscarEmpalmeAsync(
        DbTransaction transaccion, long cirugiaId, Guid personalUuid, CancellationToken cancelacion) =>
        real.BuscarEmpalmeAsync(transaccion, cirugiaId, personalUuid, cancelacion);

    public async Task InsertarAsync(DbTransaction transaccion, EquipoQuirurgico integrante, CancellationToken cancelacion)
    {
        await real.InsertarAsync(transaccion, integrante, cancelacion);
        throw new InvalidOperationException("Falla simulada a mitad del guardado.");
    }
}
