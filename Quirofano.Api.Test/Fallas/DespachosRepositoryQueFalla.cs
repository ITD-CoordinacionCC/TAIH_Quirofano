using System.Data.Common;
using Quirofano.Api.Domain.Entidades;
using Quirofano.Api.Domain.POCOS;
using Quirofano.Api.Infraestructura.Repository;
using Quirofano.Api.Presenters.Interfaces;

namespace Quirofano.Api.Test.Fallas;

/// <summary>Repositorio que falla a mitad del guardado del pedido: el encabezado ya se insertó, pero sus medicamentos no.</summary>
public sealed class DespachosRepositoryQueFalla : IDespachosRepository
{
    private readonly DespachosRepository real = new();

    public Task<CirugiaParaDespacho?> ObtenerCirugiaAsync(DbConnection conexion, string folio, CancellationToken cancelacion) =>
        real.ObtenerCirugiaAsync(conexion, folio, cancelacion);

    public Task<long> SiguienteNumeroAsync(DbConnection conexion, CancellationToken cancelacion) =>
        real.SiguienteNumeroAsync(conexion, cancelacion);

    public Task<long> InsertarAsync(DbTransaction transaccion, DespachoFarmacia despacho, CancellationToken cancelacion) =>
        real.InsertarAsync(transaccion, despacho, cancelacion);

    public Task InsertarMedicamentosAsync(
        DbTransaction transaccion, long despachoId, List<MedicamentoDespacho> medicamentos, CancellationToken cancelacion) =>
        throw new InvalidOperationException("Falla simulada a mitad del guardado.");
}
