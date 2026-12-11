using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Quirofano.Web.Models;
using Quirofano.Web.Services;

namespace Quirofano.Web.Pages.Salas;

/// <summary>ViewModel de la reposición (QX-18): el jefe de quirófano pide a Almacén material e instrumental.</summary>
public class ReposicionPageModel(RequisicionesService requisiciones) : PageModel
{
    public RequisicionForm Requisicion { get; private set; } = Vacia();

    public List<RequisicionModel> Recientes { get; private set; } = [];

    public List<string> Errores { get; private set; } = [];

    [TempData]
    public string? Mensaje { get; set; }

    public async Task OnGetAsync(CancellationToken cancelacion) => await CargarAsync(cancelacion);

    public async Task<IActionResult> OnPostAsync([Bind(Prefix = nameof(Requisicion))] RequisicionForm requisicion, CancellationToken cancelacion)
    {
        Requisicion = Completa(requisicion);
        if (!ModelState.IsValid)
        {
            await CargarAsync(cancelacion);
            return Page();
        }

        var resultado = await requisiciones.PedirAsync(requisicion, cancelacion);
        if (resultado.Valor is { } pedido)
        {
            Mensaje = $"Almacén recibió el pedido con el folio {pedido.FolioRequisicion} ({pedido.EstadoAlmacen}).";
            return RedirectToPage();
        }

        await CargarAsync(cancelacion);
        Errores.InsertRange(0, resultado.Errores);
        return Page();
    }

    public static string Hora(DateTime hora) => hora.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);

    /// <summary>Los artículos del pedido: "200 PIEZA de ALM-GASA-10X10, 1 SET de ALM-SET-LAPA-01".</summary>
    public static string Articulos(RequisicionModel pedido) =>
        string.Join(", ", pedido.Articulos.Select(a => $"{a.Cantidad} {a.Unidad} de {a.ClaveArticulo}"));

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

    private async Task CargarAsync(CancellationToken cancelacion)
    {
        var recientes = await requisiciones.ConsultarAsync(cancelacion);
        Recientes = recientes.Valor ?? [];
        Errores = recientes.Errores;
    }
}
