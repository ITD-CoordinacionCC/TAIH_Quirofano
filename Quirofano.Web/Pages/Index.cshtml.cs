using Microsoft.AspNetCore.Mvc.RazorPages;
using Quirofano.Web.Models;

namespace Quirofano.Web.Pages;

/// <summary>ViewModel del inicio: quién inició sesión y los pasos de una cirugía.</summary>
public class IndexModel : PageModel
{
    public string Usuario { get; private set; } = string.Empty;

    public string Rol { get; private set; } = string.Empty;

    public List<PaginaMenu> Recorrido => Navegacion.Recorrido;

    public void OnGet()
    {
        Usuario = User.FindFirst(Constantes.ClaimUsuario)!.Value;
        Rol = Navegacion.NombreRol(User.FindFirst(Constantes.ClaimRol)!.Value);
    }
}
