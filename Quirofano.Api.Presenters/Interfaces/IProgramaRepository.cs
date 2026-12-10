using System.Data.Common;
using Quirofano.Api.Domain.Entidades;
using Quirofano.Api.Domain.POCOS;

namespace Quirofano.Api.Presenters.Interfaces;

public interface IProgramaRepository : IRepository<Cirugia>
{
    /// <summary>
    /// Las cirugías que empiezan ese día, de la sala y el estado si se piden. Van por hora de
    /// inicio y sala, el orden en que quedaron programadas.
    /// </summary>
    Task<List<CirugiaDelPrograma>> ConsultarAsync(DbConnection conexion, FiltroPrograma filtro, CancellationToken cancelacion);
}
