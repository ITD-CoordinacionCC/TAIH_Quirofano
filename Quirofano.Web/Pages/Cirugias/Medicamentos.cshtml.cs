using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Quirofano.Web.Models;
using Quirofano.Web.Services;

namespace Quirofano.Web.Pages.Cirugias;

/// <summary>ViewModel del pedido de medicamentos (QX-22): el anestesiólogo los pide a Farmacia para una cirugía.</summary>
public class MedicamentosPageModel(CirugiasService servicio) : PaginaCirugia(servicio)
{
    public PedidoMedicamentosForm Pedido { get; private set; } = Completa(new PedidoMedicamentosForm());

    public List<string> Errores { get; private set; } = [];

    /// <summary>Los anestesiólogos del equipo, para elegir por nombre; vacío si no hay o no se pudieron consultar.</summary>
    public List<IntegranteEquipoModel> Anestesiologos { get; private set; } = [];

    public SelectList OpcionesAnestesiologo => new(
        Anestesiologos, nameof(IntegranteEquipoModel.PersonalUuid), nameof(IntegranteEquipoModel.NombreCompleto), Pedido.AnestesiologoUuid);

    /// <summary>El formulario aparece cuando ya se eligió la cirugía, o al mostrar los errores de un envío.</summary>
    public bool MostrarFormulario => !string.IsNullOrWhiteSpace(Folio) || HttpMethods.IsPost(Request.Method);

    public async Task OnGetAsync(CancellationToken cancelacion)
    {
        Pedido.FolioCirugia = Folio;
        Errores = await CargarEquipoAsync(cancelacion);
    }

    public async Task<IActionResult> OnPostAsync([Bind(Prefix = nameof(Pedido))] PedidoMedicamentosForm pedido, CancellationToken cancelacion)
    {
        Pedido = Completa(pedido);
        Folio = pedido.FolioCirugia;
        if (!ModelState.IsValid)
        {
            await CargarEquipoAsync(cancelacion);
            return Page();
        }

        var resultado = await Cirugias.PedirMedicamentosAsync(pedido, cancelacion);
        if (resultado.Valor is { } despacho)
        {
            Mensaje = Recibido(despacho);
            return RedirectToPage(new { folio = despacho.FolioCirugia });
        }

        Errores = resultado.Errores;
        await CargarEquipoAsync(cancelacion);
        return Page();
    }

    /// <summary>Regresa los errores de la consulta, que solo se muestran al abrir la página.</summary>
    private async Task<List<string>> CargarEquipoAsync(CancellationToken cancelacion)
    {
        if (string.IsNullOrWhiteSpace(Folio))
        {
            return [];
        }

        var resultado = await Cirugias.ConsultarAnestesiaAsync(Folio, cancelacion);
        Anestesiologos = resultado.Valor?.Anestesiologos ?? [];
        return resultado.Errores;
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
