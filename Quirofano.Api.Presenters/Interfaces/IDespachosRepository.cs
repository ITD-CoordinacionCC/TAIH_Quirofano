using System.Data.Common;
using Quirofano.Api.Domain.Entidades;
using Quirofano.Api.Domain.POCOS;

namespace Quirofano.Api.Presenters.Interfaces;

public interface IDespachosRepository : IRepository<DespachoFarmacia>
{
    Task<CirugiaParaDespacho?> ObtenerCirugiaAsync(DbConnection conexion, string folio, CancellationToken cancelacion);

    /// <summary>El siguiente número para el folioReferencia de un pedido; no se repite aunque el pedido no se guarde.</summary>
    Task<long> SiguienteNumeroAsync(DbConnection conexion, CancellationToken cancelacion);

    /// <summary>Guarda el pedido y regresa su id; sus medicamentos se guardan aparte, en la misma transacción.</summary>
    Task<long> InsertarAsync(DbTransaction transaccion, DespachoFarmacia despacho, CancellationToken cancelacion);

    Task InsertarMedicamentosAsync(DbTransaction transaccion, long despachoId, List<MedicamentoDespacho> medicamentos, CancellationToken cancelacion);
}
