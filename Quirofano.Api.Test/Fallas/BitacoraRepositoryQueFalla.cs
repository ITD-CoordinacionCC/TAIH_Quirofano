using System.Data.Common;
using Quirofano.Api.Domain.Entidades;
using Quirofano.Api.Domain.POCOS;
using Quirofano.Api.Infraestructura.Repository;
using Quirofano.Api.Presenters.Interfaces;

namespace Quirofano.Api.Test.Fallas;

/// <summary>Repositorio que falla a mitad del guardado de la bitácora: el estado de la sala ya cambió, pero la acción no se inserta.</summary>
public sealed class BitacoraRepositoryQueFalla : IBitacoraRepository
{
    private readonly BitacoraRepository real = new();

    public Task<SalaBitacora?> ObtenerSalaAsync(DbTransaction transaccion, string claveSala, CancellationToken cancelacion) =>
        real.ObtenerSalaAsync(transaccion, claveSala, cancelacion);

    public Task CambiarEstadoSalaAsync(DbTransaction transaccion, long salaId, string estado, CancellationToken cancelacion) =>
        real.CambiarEstadoSalaAsync(transaccion, salaId, estado, cancelacion);

    public Task<EquipoMedico?> ObtenerEquipoAsync(DbTransaction transaccion, string numeroInventario, CancellationToken cancelacion) =>
        real.ObtenerEquipoAsync(transaccion, numeroInventario, cancelacion);

    public Task<long> GuardarEquipoAsync(DbTransaction transaccion, EquipoMedico equipo, CancellationToken cancelacion) =>
        real.GuardarEquipoAsync(transaccion, equipo, cancelacion);

    public Task InsertarAsync(DbTransaction transaccion, AccionBitacora accion, CancellationToken cancelacion) =>
        throw new InvalidOperationException("Falla simulada a mitad del guardado.");

    public Task<List<AccionBitacoraRegistrada>> ConsultarAsync(DbConnection conexion, FiltroBitacora filtro, CancellationToken cancelacion) =>
        real.ConsultarAsync(conexion, filtro, cancelacion);
}
