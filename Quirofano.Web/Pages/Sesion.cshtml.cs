using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Quirofano.Web.Models;

namespace Quirofano.Web.Pages;

/// <summary>Cerrar la sesión y avisar cuando Seguridad no dejó entrar.</summary>
public class SesionModel : PageModel
{
    public void OnGet()
    {
    }

    /// <summary>Cierra la sesión de la Web y la de Seguridad (/connect/logout).</summary>
    public IActionResult OnPostSalir() => SignOut(
        new AuthenticationProperties { RedirectUri = Constantes.RutaInicio },
        CookieAuthenticationDefaults.AuthenticationScheme,
        OpenIdConnectDefaults.AuthenticationScheme);
}
