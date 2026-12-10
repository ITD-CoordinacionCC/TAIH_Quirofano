using System.Data.Common;
using Quirofano.Api.Domain.Entidades;
using Quirofano.Api.Domain.POCOS;
using Quirofano.Api.Infraestructura.Repository;
using Quirofano.Api.Presenters.Interfaces;

namespace Quirofano.Api.Test.Fallas;

/// <summary>Repositorio que falla a mitad del guardado de la nota: la nota ya se guardó, pero las piezas lanzan una excepción.</summary>
public sealed class NotaPostoperatoriaRepositoryQueFalla : INotaPostoperatoriaRepository
{
    private readonly NotaPostoperatoriaRepository real = new();

    public Task<CirugiaConPaciente?> ObtenerCirugiaAsync(DbConnection conexion, string folio, CancellationToken cancelacion) =>
        real.ObtenerCirugiaAsync(conexion, folio, cancelacion);

    public Task<(NotaPostoperatoriaRegistrada Nota, List<PiezaPatologia> Piezas)?> ObtenerAsync(
        DbConnection conexion, long cirugiaId, CancellationToken cancelacion) =>
        real.ObtenerAsync(conexion, cirugiaId, cancelacion);

    public Task<long?> InsertarAsync(DbTransaction transaccion, NotaPostoperatoriaRegistrada nota, CancellationToken cancelacion) =>
        real.InsertarAsync(transaccion, nota, cancelacion);

    public Task InsertarPiezasAsync(DbTransaction transaccion, long notaId, List<PiezaPatologia> piezas, CancellationToken cancelacion) =>
        throw new InvalidOperationException("Falla simulada a mitad del guardado.");
}
