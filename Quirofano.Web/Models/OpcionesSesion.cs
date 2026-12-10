namespace Quirofano.Web.Models;

public sealed class OpcionesSesion
{
    public const string Seccion = "Sesion";

    /// <summary>
    /// true (por defecto): la cookie de sesión es Secure siempre. false: solo es Secure cuando la
    /// petición llega por HTTPS, para servir la Web por HTTP en un servidor sin certificado.
    /// </summary>
    public bool CookieSoloHttps { get; init; } = true;
}
