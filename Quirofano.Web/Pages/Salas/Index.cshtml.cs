using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Quirofano.Web.Models;
using Quirofano.Web.Services;

namespace Quirofano.Web.Pages.Salas;

/// <summary>ViewModel de las salas: consultar (QX-01.4), registrar (QX-01.1 a QX-01.3) y cambiar estado (QX-01.5).</summary>
public class IndexModel(SalasService salas) : PageModel
{
    public List<SalaModel> Salas { get; private set; } = [];

    public List<string> Errores { get; private set; } = [];

    public RegistroSalaForm Registro { get; private set; } = new();

    [TempData]
    public string? Mensaje { get; set; }

    public bool PuedeAdministrar => CatalogosSala.RolesAdministradores.Exists(User.IsInRole);

    public async Task OnGetAsync(CancellationToken cancelacion) => await CargarAsync(cancelacion);

    public async Task<IActionResult> OnPostRegistrarAsync(
        [Bind(Prefix = nameof(Registro))] RegistroSalaForm registro, CancellationToken cancelacion)
    {
        Registro = registro;
        if (!ModelState.IsValid)
        {
            await CargarAsync(cancelacion);
            return Page();
        }

        var resultado = await salas.RegistrarAsync(registro, cancelacion);
        return await ResponderAsync(resultado, $"Se registró la sala {registro.ClaveSala}.", cancelacion);
    }

    public async Task<IActionResult> OnPostCambiarEstadoAsync(string claveSala, string estado, CancellationToken cancelacion)
    {
        var resultado = await salas.CambiarEstadoAsync(claveSala, estado, cancelacion);
        return await ResponderAsync(resultado, $"La sala {claveSala} quedó en {estado}.", cancelacion);
    }

    /// <summary>Con éxito vuelve a la lista con un mensaje; con error, muestra los mensajes de la API.</summary>
    private async Task<IActionResult> ResponderAsync(ResultadoApi<SalaModel> resultado, string mensaje, CancellationToken cancelacion)
    {
        if (resultado.EsExitoso)
        {
            Mensaje = mensaje;
            return RedirectToPage();
        }

        await CargarAsync(cancelacion);
        Errores.InsertRange(0, resultado.Errores);
        return Page();
    }

    private async Task CargarAsync(CancellationToken cancelacion)
    {
        var resultado = await salas.ConsultarAsync(cancelacion);
        Salas = resultado.Valor ?? [];
        Errores = resultado.Errores;
    }
}
