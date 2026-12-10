using System.Data.Common;
using Quirofano.Api.Domain.Entidades;
using Quirofano.Api.Domain.POCOS;

namespace Quirofano.Api.Presenters.Interfaces;

public interface INotaPostoperatoriaRepository : IRepository<NotaPostoperatoriaRegistrada>
{
    /// <summary>La cirugía con su paciente, su procedimiento y su diagnóstico; null si no existe.</summary>
    Task<CirugiaConPaciente?> ObtenerCirugiaAsync(DbConnection conexion, string folio, CancellationToken cancelacion);

    /// <summary>La nota de la cirugía con sus piezas; null si no hay.</summary>
    Task<(NotaPostoperatoriaRegistrada Nota, List<PiezaPatologia> Piezas)?> ObtenerAsync(
        DbConnection conexion, long cirugiaId, CancellationToken cancelacion);

    /// <summary>Guarda la nota y regresa su id; null si la cirugía ya tenía una (QX-09.3).</summary>
    Task<long?> InsertarAsync(DbTransaction transaccion, NotaPostoperatoriaRegistrada nota, CancellationToken cancelacion);

    Task InsertarPiezasAsync(DbTransaction transaccion, long notaId, List<PiezaPatologia> piezas, CancellationToken cancelacion);
}
