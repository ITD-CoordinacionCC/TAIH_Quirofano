using Quirofano.Web.Models;

namespace Quirofano.Web.Services;

/// <summary>Cliente HTTP tipado de /api/interna/solicitudes-cirugia (QX-02.5).</summary>
public sealed class SolicitudesService(HttpClient cliente) : ClienteApi(cliente)
{
    public Task<ResultadoApi<List<SolicitudModel>>> ConsultarPendientesAsync(CancellationToken cancelacion) =>
        EnviarAsync<List<SolicitudModel>>(new HttpRequestMessage(HttpMethod.Get, Constantes.RutaSolicitudes), cancelacion);

    public Task<ResultadoApi<SolicitudModel>> RechazarAsync(RechazoSolicitudForm rechazo, CancellationToken cancelacion) =>
        EnviarAsync<SolicitudModel>(
            new HttpRequestMessage(HttpMethod.Post, $"{Constantes.RutaSolicitudes}/{Uri.EscapeDataString(rechazo.FolioSolicitud)}/rechazo")
            {
                Content = Cuerpo(Constantes.TipoSolicitud, new Rechazo(rechazo.Motivo)),
            },
            cancelacion);

    private sealed record Rechazo(string Motivo);
}
