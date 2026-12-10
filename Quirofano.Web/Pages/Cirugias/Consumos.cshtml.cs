using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Quirofano.Web.Models;
using Quirofano.Web.Services;

namespace Quirofano.Web.Pages.Cirugias;

/// <summary>
/// ViewModel de los consumos (QX-10): la circulante busca la cirugía y registra material,
/// medicamentos o unidades de sangre. La API avisa a Almacén o a Banco de Sangre.
/// </summary>
public class ConsumosPageModel(CirugiasService cirugias) : PageModel
{
    /// <summary>Folio de la cirugía que se muestra; llega en el query string.</summary>
    [BindProperty(SupportsGet = true)]
    public string? Folio { get; set; }

    public ConsumosCirugiaModel? Cirugia { get; private set; }

    /// <summary>Se registra con la cirugía en curso o terminada (la API lo vuelve a validar).</summary>
    public bool PuedeRegistrar => Cirugia is not null && Constantes.EstadosConsumo.Contains(Cirugia.EstadoCirugia);

    public List<string> Tipos => Constantes.TiposConsumo;

    public SelectList Circulantes =>
        new(Cirugia?.Circulantes ?? [], nameof(IntegranteEquipoModel.PersonalUuid), nameof(IntegranteEquipoModel.NombreCompleto));

    public ConsumoForm Consumo { get; private set; } = new();

    public List<string> Errores { get; private set; } = [];

    [TempData]
    public string? Mensaje { get; set; }

    public async Task OnGetAsync(CancellationToken cancelacion)
    {
        Consumo = new ConsumoForm { FolioCirugia = Folio ?? string.Empty };
        await CargarAsync(cancelacion);
    }

    public async Task<IActionResult> OnPostAsync([Bind(Prefix = nameof(Consumo))] ConsumoForm consumo, CancellationToken cancelacion)
    {
        Folio = consumo.FolioCirugia;
        Consumo = consumo;
        if (!ModelState.IsValid)
        {
            await CargarAsync(cancelacion);
            return Page();
        }

        var resultado = await cirugias.RegistrarConsumoAsync(consumo, cancelacion);
        if (resultado.Valor is { } registrado)
        {
            Mensaje = $"Se registró el consumo de {Detalle(registrado)} en la cirugía {registrado.FolioCirugia}.";
            return RedirectToPage(new { folio = Folio });
        }

        await CargarAsync(cancelacion);
        Errores.InsertRange(0, resultado.Errores);
        return Page();
    }

    public static string Hora(DateTime hora) => hora.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);

    /// <summary>Qué se usó, según el tipo; el material lleva el folio de Almacén.</summary>
    public static string Detalle(ConsumoModel consumo) => consumo.Tipo switch
    {
        "MATERIAL" => $"{consumo.Cantidad} de {consumo.ClaveArticulo} (Almacén: {consumo.FolioAlmacen})",
        "MEDICAMENTO" => $"{consumo.Cantidad} de {consumo.Descripcion}",
        _ => $"la unidad {consumo.UnidadUid} de la entrega {consumo.FolioEntrega}",
    };

    private async Task CargarAsync(CancellationToken cancelacion)
    {
        if (string.IsNullOrWhiteSpace(Folio))
        {
            return;
        }

        var resultado = await cirugias.ConsultarConsumosAsync(Folio, cancelacion);
        Cirugia = resultado.Valor;
        Errores = resultado.Errores;
    }
}
