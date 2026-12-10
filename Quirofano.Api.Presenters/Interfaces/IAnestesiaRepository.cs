using System.Data.Common;
using Quirofano.Api.Domain.Entidades;
using Quirofano.Api.Domain.POCOS;

namespace Quirofano.Api.Presenters.Interfaces;

public interface IAnestesiaRepository : IRepository<RegistroAnestesico>
{
    /// <summary>La cirugía con su paciente; null si no existe.</summary>
    Task<CirugiaConPaciente?> ObtenerCirugiaAsync(DbConnection conexion, string folio, CancellationToken cancelacion);

    /// <summary>El registro anestésico de la cirugía con sus medicamentos y eventos; null si no hay.</summary>
    Task<(RegistroAnestesico Anestesia, List<MedicamentoAnestesia> Medicamentos, List<EventoAnestesia> Eventos)?> ObtenerAsync(
        DbConnection conexion, long cirugiaId, CancellationToken cancelacion);

    /// <summary>Guarda el registro y regresa su id; null si la cirugía ya tenía uno (QX-08.3).</summary>
    Task<long?> InsertarAsync(DbTransaction transaccion, RegistroAnestesico anestesia, CancellationToken cancelacion);

    Task InsertarMedicamentosAsync(
        DbTransaction transaccion, long anestesiaId, List<MedicamentoAnestesia> medicamentos, CancellationToken cancelacion);

    Task InsertarEventosAsync(DbTransaction transaccion, long anestesiaId, List<EventoAnestesia> eventos, CancellationToken cancelacion);
}
