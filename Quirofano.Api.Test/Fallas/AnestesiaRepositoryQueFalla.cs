using System.Data.Common;
using Quirofano.Api.Domain.Entidades;
using Quirofano.Api.Domain.POCOS;
using Quirofano.Api.Infraestructura.Repository;
using Quirofano.Api.Presenters.Interfaces;

namespace Quirofano.Api.Test.Fallas;

/// <summary>
/// Repositorio que falla a mitad del guardado del registro anestésico: el registro y sus
/// medicamentos ya se guardaron, pero los eventos lanzan una excepción.
/// </summary>
public sealed class AnestesiaRepositoryQueFalla : IAnestesiaRepository
{
    private readonly AnestesiaRepository real = new();

    public Task<CirugiaConPaciente?> ObtenerCirugiaAsync(DbConnection conexion, string folio, CancellationToken cancelacion) =>
        real.ObtenerCirugiaAsync(conexion, folio, cancelacion);

    public Task<(RegistroAnestesico Anestesia, List<MedicamentoAnestesia> Medicamentos, List<EventoAnestesia> Eventos)?> ObtenerAsync(
        DbConnection conexion, long cirugiaId, CancellationToken cancelacion) =>
        real.ObtenerAsync(conexion, cirugiaId, cancelacion);

    public Task<long?> InsertarAsync(DbTransaction transaccion, RegistroAnestesico anestesia, CancellationToken cancelacion) =>
        real.InsertarAsync(transaccion, anestesia, cancelacion);

    public Task InsertarMedicamentosAsync(
        DbTransaction transaccion, long anestesiaId, List<MedicamentoAnestesia> medicamentos, CancellationToken cancelacion) =>
        real.InsertarMedicamentosAsync(transaccion, anestesiaId, medicamentos, cancelacion);

    public Task InsertarEventosAsync(DbTransaction transaccion, long anestesiaId, List<EventoAnestesia> eventos, CancellationToken cancelacion) =>
        throw new InvalidOperationException("Falla simulada a mitad del guardado.");
}
