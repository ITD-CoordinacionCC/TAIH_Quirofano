using System.Data.Common;
using Quirofano.Api.Domain.Entidades;
using Quirofano.Api.Domain.POCOS;

namespace Quirofano.Api.Presenters.Interfaces;

public interface IConsumosRepository : IRepository<ConsumoCirugia>
{
    /// <summary>La cirugía; null si no existe.</summary>
    Task<CirugiaConPaciente?> ObtenerCirugiaAsync(DbConnection conexion, string folio, CancellationToken cancelacion);

    /// <summary>Los consumos de la cirugía, en el orden en que se registraron.</summary>
    Task<List<ConsumoCirugia>> ConsultarAsync(DbConnection conexion, long cirugiaId, CancellationToken cancelacion);

    /// <summary>Si la unidad de sangre ya se registró como usada, en cualquier cirugía.</summary>
    Task<bool> UnidadRegistradaAsync(DbConnection conexion, Guid unidadUid, CancellationToken cancelacion);

    /// <summary>false si la unidad de sangre ya estaba registrada: no guarda nada.</summary>
    Task<bool> InsertarAsync(DbConnection conexion, ConsumoCirugia consumo, CancellationToken cancelacion);
}
