using Quirofano.Web.Models;

namespace Quirofano.Web.Services;

/// <summary>Cliente HTTP tipado de /api/interna/cirugias: lista de cirugía segura, conteo y terminación (QX-07).</summary>
public sealed class CirugiasService(HttpClient cliente) : ClienteApi(cliente)
{
    public Task<ResultadoApi<ListaCirugiaSeguraModel>> ConsultarCirugiaSeguraAsync(string folioCirugia, CancellationToken cancelacion) =>
        EnviarAsync<ListaCirugiaSeguraModel>(new HttpRequestMessage(HttpMethod.Get, $"{Ruta(folioCirugia)}/cirugia-segura"), cancelacion);

    public Task<ResultadoApi<FaseRegistradaModel>> RegistrarFaseAsync(FaseForm fase, CancellationToken cancelacion) =>
        EnviarAsync<FaseRegistradaModel>(
            new HttpRequestMessage(HttpMethod.Post, $"{Ruta(fase.FolioCirugia)}/cirugia-segura/{Uri.EscapeDataString(fase.Fase)}")
            {
                Content = Cuerpo(Constantes.TipoFaseCirugiaSegura, new Fase(fase.Puntos)),
            },
            cancelacion);

    public Task<ResultadoApi<ConteoModel>> RegistrarConteoAsync(ConteoForm conteo, CancellationToken cancelacion) =>
        EnviarAsync<ConteoModel>(
            new HttpRequestMessage(HttpMethod.Put, $"{Ruta(conteo.FolioCirugia)}/conteo")
            {
                Content = Cuerpo(
                    Constantes.TipoConteoQuirurgico,
                    new Conteo(conteo.GasasEntregadas, conteo.GasasContadas, conteo.InstrumentalEntregado,
                        conteo.InstrumentalContado, conteo.InstrumentalNoUtilizado)),
            },
            cancelacion);

    public Task<ResultadoApi<CirugiaTerminadaModel>> TerminarAsync(string folioCirugia, CancellationToken cancelacion) =>
        EnviarAsync<CirugiaTerminadaModel>(new HttpRequestMessage(HttpMethod.Post, $"{Ruta(folioCirugia)}/terminacion"), cancelacion);

    private static string Ruta(string folioCirugia) => $"{Constantes.RutaCirugias}/{Uri.EscapeDataString(folioCirugia)}";

    private sealed record Fase(List<string> PuntosConfirmados);

    private sealed record Conteo(
        int? GasasEntregadas, int? GasasContadas, int? InstrumentalEntregado, int? InstrumentalContado, int? InstrumentalNoUtilizado);
}
