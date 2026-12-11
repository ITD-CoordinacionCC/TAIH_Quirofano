using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Quirofano.Web.Models;
using Quirofano.Web.Services;

namespace Quirofano.Web.Pages.Salas;

/// <summary>
/// ViewModel de la bitácora del quirófano (QX-15): el personal registra limpiezas, esterilización
/// y acciones de equipo, y consulta el reporte por fecha, sala, equipo o tipo.
/// </summary>
public class BitacoraPageModel(BitacoraService bitacora, SalasService salas) : PageModel
{
    /// <summary>yyyy-MM-dd; sin fecha, la API da el reporte de hoy.</summary>
    [BindProperty(SupportsGet = true)]
    public string? Fecha { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? ClaveSala { get; set; }

    /// <summary>Número de inventario o clave del artículo.</summary>
    [BindProperty(SupportsGet = true)]
    public string? Equipo { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? Tipo { get; set; }

    public BitacoraModel? Reporte { get; private set; }

    public List<SalaModel> Salas { get; private set; } = [];

    public AccionBitacoraForm Accion { get; private set; } = new();

    public SelectList SalasAccion => new(Salas, nameof(SalaModel.ClaveSala), nameof(SalaModel.ClaveSala), Accion.ClaveSala);

    public SelectList SalasFiltro => new(Salas, nameof(SalaModel.ClaveSala), nameof(SalaModel.ClaveSala), ClaveSala);

    public SelectList TiposAccion => new(Constantes.AccionesBitacora, Accion.Tipo);

    public SelectList TiposFiltro => new(Constantes.AccionesBitacora, Tipo);

    public List<string> Errores { get; private set; } = [];

    [TempData]
    public string? Mensaje { get; set; }

    public async Task OnGetAsync(CancellationToken cancelacion) => await CargarAsync(cancelacion);

    public async Task<IActionResult> OnPostAsync([Bind(Prefix = nameof(Accion))] AccionBitacoraForm accion, CancellationToken cancelacion)
    {
        Accion = accion;
        if (!ModelState.IsValid)
        {
            await CargarAsync(cancelacion);
            return Page();
        }

        var resultado = await bitacora.RegistrarAsync(accion, cancelacion);
        if (resultado.Valor is { } registrada)
        {
            Mensaje = $"Se registró {registrada.Tipo} a las {Hora(registrada.RegistradaEn)}" + (registrada.EstadoResultante is { } estado ? $"; quedó {estado}." : ".");
            return RedirectToPage();
        }

        await CargarAsync(cancelacion);
        Errores.InsertRange(0, resultado.Errores);
        return Page();
    }

    public static string Hora(DateTime hora) => hora.ToString("HH:mm", CultureInfo.InvariantCulture);

    /// <summary>Sobre qué se hizo la acción: la sala, la pieza de equipo o el instrumental.</summary>
    public static string Objeto(AccionBitacoraModel accion) =>
        accion.ClaveSala ?? (accion.NumeroInventario is { } inventario ? $"{accion.ClaveArticulo} ({inventario})" : accion.ClaveArticulo!);

    private async Task CargarAsync(CancellationToken cancelacion)
    {
        var reporte = await bitacora.ConsultarAsync(Fecha, ClaveSala, Equipo, Tipo, cancelacion);
        Reporte = reporte.Valor;
        Errores = reporte.Errores;
        Fecha = Reporte?.Fecha.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? Fecha;
        Salas = (await salas.ConsultarAsync(cancelacion)).Valor ?? [];
    }
}
