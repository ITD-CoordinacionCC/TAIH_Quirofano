using System.Data.Common;
using Quirofano.Api.Domain.Entidades;
using Quirofano.Api.Domain.POCOS;

namespace Quirofano.Api.Presenters.Interfaces;

public interface IAccesosRepository : IRepository<AccesoApi>
{
    Task InsertarAsync(DbConnection conexion, AccesoApi acceso, CancellationToken cancelacion);

    /// <summary>Las peticiones del periodo, de la más antigua a la más reciente.</summary>
    Task<List<AccesoApi>> ConsultarAsync(DbConnection conexion, RangoAccesos rango, CancellationToken cancelacion);
}
