using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Quirofano.Web.Models;
using Quirofano.Web.Services;

namespace Quirofano.Web.Pages.Cirugias;

/// <summary>ViewModel de las incidencias (QX-14): el equipo quirúrgico registra lo que pasó en una cirugía.</summary>
public class IncidenciasPageModel(CirugiasService servicio) : PaginaCirugia(servicio)
{
    public IncidenciaForm Incidencia { get; private set; } = new();

    public List<string> Tipos => Constantes.TiposIncidencia;

    public List<string> Errores { get; private set; } = [];

    /// <summary>Las personas del equipo con el rol de la sesión, para elegir por nombre quién reporta.</summary>
    public List<IntegranteEquipoModel> Companeros { get; private set; } = [];

    /// <summary>Quien reporta no está en la lista y se escribe su UUID; llega en el query string.</summary>
    [BindProperty(SupportsGet = true)]
    public bool Escribir { get; set; }

    public bool ElegirDeLaLista => Companeros.Count > 0 && !Escribir;

    public SelectList OpcionesAutor => new(
        Companeros, nameof(IntegranteEquipoModel.PersonalUuid), nameof(IntegranteEquipoModel.NombreCompleto), Incidencia.AutorUuid);

    /// <summary>El formulario aparece cuando ya se eligió la cirugía, o al mostrar los errores de un envío.</summary>
    public bool MostrarFormulario => !string.IsNullOrWhiteSpace(Folio) || HttpMethods.IsPost(Request.Method);

    public async Task OnGetAsync(CancellationToken cancelacion)
    {
        Incidencia.FolioCirugia = Folio;
        Errores = await CargarCompanerosAsync(cancelacion);
    }

    public async Task<IActionResult> OnPostAsync([Bind(Prefix = nameof(Incidencia))] IncidenciaForm incidencia, CancellationToken cancelacion)
    {
        Incidencia = incidencia;
        Folio = incidencia.FolioCirugia;
        if (!ModelState.IsValid)
        {
            await CargarCompanerosAsync(cancelacion);
            return Page();
        }

        var resultado = await Cirugias.RegistrarIncidenciaAsync(incidencia, cancelacion);
        if (resultado.Valor is { } registrada)
        {
            Mensaje = $"Se registró la incidencia de la cirugía {registrada.FolioCirugia}; folio en Expediente {registrada.FolioDocumento}.";
            return RedirectToPage(new { folio = registrada.FolioCirugia });
        }

        Errores = resultado.Errores;
        await CargarCompanerosAsync(cancelacion);
        return Page();
    }

    private static readonly List<string> RolesConCompaneros =
        [Constantes.RolCirujano, Constantes.RolAnestesiologo, Constantes.RolEnfermeria];

    /// <summary>
    /// La API solo deja consultar el equipo completo al jefe, así que cada rol lo toma de la consulta
    /// que ya puede hacer: la nota (cirujanos), la anestesia (anestesiólogos) o los consumos
    /// (circulantes). Regresa los errores, que solo se muestran al abrir la página.
    /// </summary>
    private async Task<List<string>> CargarCompanerosAsync(CancellationToken cancelacion)
    {
        if (string.IsNullOrWhiteSpace(Folio))
        {
            return [];
        }

        var (personas, errores) = RolesConCompaneros.Find(User.IsInRole) switch
        {
            Constantes.RolCirujano => Personas(await Cirugias.ConsultarNotaAsync(Folio, cancelacion), nota => nota.Cirujanos),
            Constantes.RolAnestesiologo => Personas(await Cirugias.ConsultarAnestesiaAsync(Folio, cancelacion), a => a.Anestesiologos),
            Constantes.RolEnfermeria => Personas(await Cirugias.ConsultarConsumosAsync(Folio, cancelacion), c => c.Circulantes),
            _ => ([], []),
        };
        Companeros = personas;
        return errores;
    }

    private static (List<IntegranteEquipoModel> Personas, List<string> Errores) Personas<T>(
        ResultadoApi<T> resultado, Func<T, List<IntegranteEquipoModel>> elegir)
        where T : class =>
        (resultado.Valor is { } valor ? elegir(valor) : [], resultado.Errores);
}
