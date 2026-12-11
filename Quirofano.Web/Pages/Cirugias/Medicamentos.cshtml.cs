using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Quirofano.Web.Models;
using Quirofano.Web.Services;

namespace Quirofano.Web.Pages.Cirugias;

/// <summary>ViewModel del pedido de medicamentos (QX-22): el anestesiólogo los pide a Farmacia para una cirugía.</summary>
public class MedicamentosPageModel(CirugiasService servicio) : PaginaCirugia(servicio)
{
    public PedidoMedicamentosForm Pedido { get; private set; } = Completa(new PedidoMedicamentosForm());

    public List<string> Errores { get; private set; } = [];

    /// <summary>El formulario aparece cuando ya se eligió la cirugía, o al mostrar los errores de un envío.</summary>
    public bool MostrarFormulario => !string.IsNullOrWhiteSpace(Folio) || HttpMethods.IsPost(Request.Method);

    public void OnGet() => Pedido.FolioCirugia = Folio;

    public async Task<IActionResult> OnPostAsync([Bind(Prefix = nameof(Pedido))] PedidoMedicamentosForm pedido, CancellationToken cancelacion)
    {
        Pedido = Completa(pedido);
        Folio = pedido.FolioCirugia;
        if (!ModelState.IsValid)
        {
            return Page();
        }

        var resultado = await Cirugias.PedirMedicamentosAsync(pedido, cancelacion);
        if (resultado.Valor is { } despacho)
        {
            Mensaje = Recibido(despacho);
            return RedirectToPage(new { folio = despacho.FolioCirugia });
        }

        Errores = resultado.Errores;
        return Page();
    }

    /// <summary>Avisa también cuando el pedido salió sin las alergias validadas, para que Farmacia no sea la primera en notarlo.</summary>
    private static string Recibido(DespachoFarmaciaModel despacho)
    {
        var mensaje = $"Farmacia recibió el pedido de la cirugía {despacho.FolioCirugia} con el folio {despacho.FolioDespacho} ({despacho.EstadoFarmacia}).";
        return despacho.AlergiasValidadasExpediente
            ? mensaje
            : $"{mensaje} Se envió sin las alergias validadas: la verificación preoperatoria no las ha confirmado.";
    }

    /// <summary>El formulario siempre muestra los renglones de medicamentos, con lo que ya se escribió.</summary>
    private static PedidoMedicamentosForm Completa(PedidoMedicamentosForm pedido)
    {
        while (pedido.Medicamentos.Count < Constantes.RenglonesMedicamentos)
        {
            pedido.Medicamentos.Add(new MedicamentoPedidoForm());
        }

        return pedido;
    }
}
