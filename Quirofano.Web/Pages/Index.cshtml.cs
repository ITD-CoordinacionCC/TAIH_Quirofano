using Microsoft.AspNetCore.Mvc.RazorPages;
using Quirofano.Web.Models;

namespace Quirofano.Web.Pages;

public class IndexModel : PageModel
{
    public string Usuario { get; private set; } = string.Empty;

    public string Rol { get; private set; } = string.Empty;

    public void OnGet()
    {
        Usuario = User.FindFirst(Constantes.ClaimUsuario)!.Value;
        Rol = User.FindFirst(Constantes.ClaimRol)!.Value;
    }
}
