using Quirofano.Web.Models;

namespace Quirofano.Web.Services;

/// <summary>Cliente HTTP tipado de /api/interna/cirugias: equipo (QX-05), lista de cirugía segura, conteo y terminación (QX-07).</summary>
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

    public Task<ResultadoApi<List<IntegranteEquipoModel>>> ConsultarEquipoAsync(string folioCirugia, CancellationToken cancelacion) =>
        EnviarAsync<List<IntegranteEquipoModel>>(new HttpRequestMessage(HttpMethod.Get, $"{Ruta(folioCirugia)}/equipo"), cancelacion);

    public Task<ResultadoApi<IntegranteEquipoModel>> AsignarAsync(IntegranteForm integrante, CancellationToken cancelacion) =>
        EnviarAsync<IntegranteEquipoModel>(
            new HttpRequestMessage(HttpMethod.Post, $"{Ruta(integrante.FolioCirugia)}/equipo")
            {
                Content = Cuerpo(Constantes.TipoIntegranteEquipo, new Integrante(integrante.PersonalUuid, integrante.Rol)),
            },
            cancelacion);

    private static string Ruta(string folioCirugia) => $"{Constantes.RutaCirugias}/{Uri.EscapeDataString(folioCirugia)}";

    private sealed record Fase(List<string> PuntosConfirmados);

    private sealed record Integrante(Guid? PersonalUuid, string Rol);

    private sealed record Conteo(
        int? GasasEntregadas, int? GasasContadas, int? InstrumentalEntregado, int? InstrumentalContado, int? InstrumentalNoUtilizado);
}
