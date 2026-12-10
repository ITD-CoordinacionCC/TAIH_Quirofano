using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Quirofano.Web.Models;
using Quirofano.Web.Services;

namespace Quirofano.Web.Pages;

public class LoginModel(AutenticacionService autenticacion, SesionService sesion) : PageModel
{
    private const int UsuarioLongitudMaxima = 60;
    private const int ContrasenaLongitudMaxima = 72;

    private static readonly Dictionary<EstadoLogin, string> MensajesError = new()
    {
        [EstadoLogin.CredencialesInvalidas] = "El usuario o la contraseña no son válidos.",
        [EstadoLogin.CuentaNoPermitida] = "Esta cuenta no puede entrar a la interfaz del quirófano.",
        [EstadoLogin.ServicioNoDisponible] = "No se pudo iniciar sesión en este momento. Intenta más tarde.",
    };

    [BindProperty]
    [Required(ErrorMessage = "El usuario es obligatorio.")]
    [StringLength(UsuarioLongitudMaxima, ErrorMessage = "El usuario admite hasta 60 caracteres.")]
    [Display(Name = "Usuario")]
    public string Usuario { get; set; } = string.Empty;

    [BindProperty]
    [Required(ErrorMessage = "La contraseña es obligatoria.")]
    [StringLength(ContrasenaLongitudMaxima, ErrorMessage = "La contraseña admite hasta 72 caracteres.")]
    [DataType(DataType.Password)]
    [Display(Name = "Contraseña")]
    public string Contrasena { get; set; } = string.Empty;

    [BindProperty(SupportsGet = true)]
    public string? ReturnUrl { get; set; }

    public string? Error { get; private set; }

    public void OnGet()
    {
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancelacion)
    {
        if (!ModelState.IsValid)
        {
            return Page();
        }

        var resultado = await autenticacion.ObtenerTokenAsync(Usuario, Contrasena, cancelacion);
        var estado = resultado.Token is null ? resultado.Estado : await sesion.IniciarAsync(HttpContext, resultado.Token);
        if (estado != EstadoLogin.Exitoso)
        {
            Error = MensajesError[estado];
            return Page();
        }

        return LocalRedirect(Url.IsLocalUrl(ReturnUrl) ? ReturnUrl : Constantes.RutaInicio);
    }

    public async Task<IActionResult> OnPostSalirAsync()
    {
        await sesion.CerrarAsync(HttpContext);
        return RedirectToPage(Constantes.PaginaLogin);
    }
}
