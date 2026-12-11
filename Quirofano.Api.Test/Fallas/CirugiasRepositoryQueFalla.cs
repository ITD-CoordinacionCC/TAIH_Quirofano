using System.Data.Common;
using Quirofano.Api.Domain.Entidades;
using Quirofano.Api.Domain.POCOS;
using Quirofano.Api.Infraestructura.Repository;
using Quirofano.Api.Presenters.Interfaces;

namespace Quirofano.Api.Test.Fallas;

/// <summary>
/// Repositorio que falla a mitad del guardado de la programación: la cirugía ya se insertó y
/// Banco de Sangre y Piso ya respondieron, pero la confirmación lanza una excepción.
/// </summary>
public sealed class CirugiasRepositoryQueFalla : ICirugiasRepository
{
    private readonly CirugiasRepository real = new();

    public Task<SolicitudPorProgramar?> ObtenerSolicitudAsync(DbTransaction transaccion, string folioSolicitud, CancellationToken cancelacion) =>
        real.ObtenerSolicitudAsync(transaccion, folioSolicitud, cancelacion);

    public Task<long?> ObtenerSalaIdAsync(DbTransaction transaccion, string claveSala, CancellationToken cancelacion) =>
        real.ObtenerSalaIdAsync(transaccion, claveSala, cancelacion);

    public Task<Cirugia?> InsertarAsync(DbTransaction transaccion, Cirugia cirugia, CancellationToken cancelacion) =>
        real.InsertarAsync(transaccion, cirugia, cancelacion);

    public Task<List<CirugiaEnAgenda>> ConsultarAgendaSalaAsync(
        DbTransaction transaccion, long salaId, DateTime desde, CancellationToken cancelacion) =>
        real.ConsultarAgendaSalaAsync(transaccion, salaId, desde, cancelacion);

    public Task<SalaDestino?> BuscarSalaLibreAsync(DbTransaction transaccion, Intervalo horario, CancellationToken cancelacion) =>
        real.BuscarSalaLibreAsync(transaccion, horario, cancelacion);

    public Task<List<CompromisoEquipo>> ConsultarCompromisosEquipoAsync(
        DbTransaction transaccion, long salaId, List<long> cirugiaIds, DateTime desde, CancellationToken cancelacion) =>
        real.ConsultarCompromisosEquipoAsync(transaccion, salaId, cirugiaIds, desde, cancelacion);

    public Task RetrasarAsync(DbTransaction transaccion, RetrasoCirugia retraso, DateTime fecha, CancellationToken cancelacion) =>
        real.RetrasarAsync(transaccion, retraso, fecha, cancelacion);

    public Task ConfirmarAsync(DbTransaction transaccion, Cirugia cirugia, CancellationToken cancelacion) =>
        throw new InvalidOperationException("Falla simulada a mitad del guardado.");
}
