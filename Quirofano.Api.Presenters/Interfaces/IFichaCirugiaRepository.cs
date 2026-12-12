using System.Data.Common;
using Quirofano.Api.Domain.Entidades;
using Quirofano.Api.Domain.POCOS;

namespace Quirofano.Api.Presenters.Interfaces;

public interface IFichaCirugiaRepository : IRepository<Cirugia>
{
    /// <summary>La ficha de la cirugía por su folio; null si no existe.</summary>
    Task<FichaDeCirugia?> ObtenerAsync(DbConnection conexion, string folio, CancellationToken cancelacion);
}
