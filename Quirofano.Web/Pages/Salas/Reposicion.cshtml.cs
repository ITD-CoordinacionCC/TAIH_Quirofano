using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Quirofano.Web.Models;
using Quirofano.Web.Services;

namespace Quirofano.Web.Pages.Salas;

/// <summary>ViewModel de la reposición (QX-18): el jefe de quirófano pide a Almacén material e instrumental.</summary>
public class ReposicionPageModel(RequisicionesService requisiciones) : PageModel
{
    public RequisicionForm Requisicion { get; private set; } = Vacia();

    public List<string> Errores { get; private set; } = [];

    [TempData]
    public string? Mensaje { get; set; }

    public async Task<IActionResult> OnPostAsync([Bind(Prefix = nameof(Requisicion))] RequisicionForm requisicion, CancellationToken cancelacion)
    {
        Requisicion = Completa(requisicion);
        if (!ModelState.IsValid)
        {
            return Page();
        }

        var resultado = await requisiciones.PedirAsync(Solicitante(), requisicion, cancelacion);
        if (resultado.Valor is { } pedido)
        {
            Mensaje = $"Almacén recibió el pedido con el folio {pedido.FolioRequisicion}.";
            return RedirectToPage();
        }

        Errores = resultado.Errores;
        return Page();
    }

    /// <summary>Quien pide es la persona de la sesión; sin personalUuid, la API rechaza el pedido.</summary>
    private Guid? Solicitante() => Guid.TryParse(User.FindFirstValue(Constantes.ClaimPersonal), out var personal) ? personal : null;

    private static RequisicionForm Vacia() => Completa(new RequisicionForm());

    /// <summary>El formulario siempre muestra los renglones de artículos, con lo que ya se escribió.</summary>
    private static RequisicionForm Completa(RequisicionForm requisicion)
    {
        while (requisicion.Articulos.Count < Constantes.RenglonesReposicion)
        {
            requisicion.Articulos.Add(new ArticuloRequisicionForm());
        }

        return requisicion;
    }
}
