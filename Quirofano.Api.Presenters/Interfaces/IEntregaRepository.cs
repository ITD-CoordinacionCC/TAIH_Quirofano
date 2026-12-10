using System.Data.Common;
using Quirofano.Api.Domain.Entidades;
using Quirofano.Api.Domain.POCOS;

namespace Quirofano.Api.Presenters.Interfaces;

public interface IEntregaRepository : IRepository<EntregaRecuperacion>
{
    /// <summary>La cirugía con su paciente, su reserva de cama y su procedimiento; null si no existe.</summary>
    Task<CirugiaParaEntregar?> ObtenerCirugiaAsync(DbConnection conexion, string folio, CancellationToken cancelacion);

    /// <summary>La entrega de la cirugía; null si todavía no se entrega.</summary>
    Task<EntregaRecuperacion?> ObtenerAsync(DbConnection conexion, long cirugiaId, CancellationToken cancelacion);

    /// <summary>Guarda la entrega; regresa false si la cirugía ya tenía una (QX-13.1: una por cirugía).</summary>
    Task<bool> RegistrarAsync(DbConnection conexion, EntregaRecuperacion entrega, CancellationToken cancelacion);
}
