namespace Quirofano.Api.Presenters.Interfaces;

/// <summary>
/// Repositorio genérico de una entidad. Solo tiene los métodos que algún caso de uso usa;
/// las consultas propias de una entidad van en su repositorio específico, que lo extiende.
/// </summary>
public interface IRepository<T> where T : class;
