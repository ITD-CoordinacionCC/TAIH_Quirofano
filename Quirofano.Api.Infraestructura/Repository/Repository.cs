using Dapper;
using Quirofano.Api.Domain.POCOS;
using Quirofano.Api.Presenters.Interfaces;

namespace Quirofano.Api.Infraestructura.Repository;

public abstract class Repository<T> : IRepository<T> where T : class
{
    /// <summary>Agrega un parámetro con el DbType y el tamaño exactos de su columna.</summary>
    protected static void AgregarParametro(DynamicParameters parametros, Columna columna, object? valor) =>
        parametros.Add(columna.Nombre, valor, columna.Tipo, size: columna.Tamano);
}
