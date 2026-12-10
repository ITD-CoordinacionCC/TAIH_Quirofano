using System.Net;
using System.Text.RegularExpressions;

namespace Quirofano.Web.Test.Helpers;

public static partial class WebCliente
{
    public const string CookieSesion = "qx_sesion";
    private const string CampoAntifalsificacion = "__RequestVerificationToken";

    /// <summary>Abre la página y toma el token antifalsificación de su formulario.</summary>
    public static async Task<string> ObtenerTokenAntifalsificacionAsync(HttpClient cliente, string ruta)
    {
        var html = await cliente.GetStringAsync(ruta);
        return WebUtility.HtmlDecode(TokenAntifalsificacion().Match(html).Groups[1].Value);
    }

    public static async Task<HttpResponseMessage> IniciarSesionAsync(
        HttpClient cliente, string usuario, string contrasena, string ruta = Rutas.Login)
    {
        var token = await ObtenerTokenAntifalsificacionAsync(cliente, Rutas.Login);
        return await cliente.PostAsync(ruta, new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Usuario"] = usuario,
            ["Contrasena"] = contrasena,
            [CampoAntifalsificacion] = token,
        }));
    }

    public static async Task<HttpResponseMessage> CerrarSesionAsync(HttpClient cliente)
    {
        var token = await ObtenerTokenAntifalsificacionAsync(cliente, Rutas.Inicio);
        return await cliente.PostAsync(Rutas.Salir, new FormUrlEncodedContent(new Dictionary<string, string>
        {
            [CampoAntifalsificacion] = token,
        }));
    }

    public static string? CookieDeSesion(HttpResponseMessage respuesta) =>
        respuesta.Headers.TryGetValues("Set-Cookie", out var cookies)
            ? cookies.FirstOrDefault(c => c.StartsWith(CookieSesion + "=", StringComparison.Ordinal))
            : null;

    [GeneratedRegex("name=\"__RequestVerificationToken\" type=\"hidden\" value=\"([^\"]+)\"")]
    private static partial Regex TokenAntifalsificacion();
}
