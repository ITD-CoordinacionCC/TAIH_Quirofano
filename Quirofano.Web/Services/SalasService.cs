using Quirofano.Web.Models;

namespace Quirofano.Web.Services;

/// <summary>Cliente HTTP tipado de /api/interna/salas (QX-01).</summary>
public sealed class SalasService(HttpClient cliente) : ClienteApi(cliente)
{
    public Task<ResultadoApi<List<SalaModel>>> ConsultarAsync(CancellationToken cancelacion) =>
        EnviarAsync<List<SalaModel>>(new HttpRequestMessage(HttpMethod.Get, Constantes.RutaSalas), cancelacion);

    public Task<ResultadoApi<SalaModel>> RegistrarAsync(RegistroSalaForm sala, CancellationToken cancelacion) =>
        EnviarAsync<SalaModel>(new HttpRequestMessage(HttpMethod.Post, Constantes.RutaSalas)
        {
            Content = Cuerpo(Constantes.TipoSala, new SalaModel(sala.ClaveSala, sala.Nombre, sala.Tipo, sala.Estado)),
        }, cancelacion);

    public Task<ResultadoApi<SalaModel>> CambiarEstadoAsync(string claveSala, string estado, CancellationToken cancelacion) =>
        EnviarAsync<SalaModel>(new HttpRequestMessage(HttpMethod.Patch, $"{RutaSala(claveSala)}/estado")
        {
            Content = Cuerpo(Constantes.TipoSala, new EstadoSala(estado)),
        }, cancelacion);

    public Task<ResultadoApi<AccesoSalaModel>> ConsultarAccesoAsync(string claveSala, Guid personalUuid, CancellationToken cancelacion) =>
        EnviarAsync<AccesoSalaModel>(
            new HttpRequestMessage(HttpMethod.Get, $"{RutaSala(claveSala)}/accesos/{personalUuid}"), cancelacion);

    private static string RutaSala(string claveSala) => $"{Constantes.RutaSalas}/{Uri.EscapeDataString(claveSala)}";

    private sealed record EstadoSala(string Estado);
}
