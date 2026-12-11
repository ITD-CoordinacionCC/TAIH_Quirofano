using System.Security.Claims;

namespace Quirofano.Web.Models;

/// <summary>Una página del menú: quién puede usarla (equipo.md, "Roles") y para qué sirve.</summary>
public sealed record PaginaMenu(string Pagina, string Titulo, string Descripcion, List<string> Roles)
{
    public bool Permite(ClaimsPrincipal usuario) => Roles.Exists(usuario.IsInRole);

    /// <summary>"Jefe de quirófano, Cirujano": quién la usa, o "Todo el personal".</summary>
    public string Quien => Roles.Count == Navegacion.NombresRol.Count
        ? "Todo el personal"
        : string.Join(", ", Roles.Select(Navegacion.NombreRol));
}

/// <summary>
/// Lo que se muestra después de una acción: el mensaje, la página del siguiente paso con su folio y,
/// si antes hay un paso que hace otro rol, cuál es.
/// </summary>
public sealed record AvisoExito(string Mensaje, PaginaMenu Siguiente, string? Folio, PaginaMenu? DeOtro);

/// <summary>Un grupo del menú.</summary>
public sealed record EtapaMenu(string Titulo, List<PaginaMenu> Paginas);

/// <summary>
/// El menú agrupado por etapas y el recorrido de una cirugía. Solo decide qué se muestra; quién
/// puede hacer cada acción lo revisa la API.
/// </summary>
public static class Navegacion
{
    private const string Jefe = "QX_JEFE";
    private const string Cirujano = Constantes.RolCirujano;
    private const string Anestesiologo = Constantes.RolAnestesiologo;
    private const string Enfermeria = Constantes.RolEnfermeria;
    private const string Apoyo = "QX_APOYO";
    private const string Limpieza = "QX_LIMPIEZA";

    public static readonly Dictionary<string, string> NombresRol = new()
    {
        [Jefe] = "Jefe de quirófano",
        [Cirujano] = "Cirujano",
        [Anestesiologo] = "Anestesiólogo",
        [Enfermeria] = "Enfermería quirúrgica",
        [Apoyo] = "Apoyo quirúrgico",
        [Limpieza] = "Limpieza",
    };

    private static readonly List<string> Todos = [Jefe, Cirujano, Anestesiologo, Enfermeria, Apoyo, Limpieza];

    private static readonly PaginaMenu Solicitudes = new(
        "/Solicitudes/Index", "Solicitudes", "El cirujano programa la solicitud en una sala y ahí nace el folio de la cirugía.", [Jefe, Cirujano]);

    private static readonly PaginaMenu Programa = new(
        "/Cirugias/Programa", "Programa del día", "Las cirugías de una fecha, con su sala, folio y estado.", Todos);

    private static readonly PaginaMenu Equipo = new(
        "/Cirugias/Equipo", "Equipo quirúrgico", "Asignar a cada persona de la cirugía con su rol.", [Jefe]);

    private static readonly PaginaMenu Verificacion = new(
        "/Cirugias/Verificacion", "Verificación preoperatoria",
        "El jefe nombra al encargado y el encargado confirma que el paciente está listo.", [Jefe, Enfermeria, Anestesiologo]);

    private static readonly PaginaMenu CirugiaSegura = new(
        "/Cirugias/CirugiaSegura", "Cirugía segura", "Las tres fases de la lista, el conteo de gasas e instrumental y el fin de la cirugía.", [Enfermeria]);

    private static readonly PaginaMenu Anestesia = new(
        "/Cirugias/Anestesia", "Registro anestésico", "El tipo de anestesia, los medicamentos y los eventos.", [Anestesiologo]);

    private static readonly PaginaMenu Sangre = new(
        "/Cirugias/Sangre", "Sangre urgente", "Pedir más sangre a Banco de Sangre con la cirugía en curso.", [Anestesiologo]);

    private static readonly PaginaMenu Medicamentos = new(
        "/Cirugias/Medicamentos", "Medicamentos", "Pedir a Farmacia los medicamentos de la cirugía.", [Anestesiologo]);

    private static readonly PaginaMenu Imagen = new(
        "/Cirugias/Imagen", "Estudios de imagen", "Pedir a Imagenología un estudio con la cirugía en curso.", [Cirujano]);

    private static readonly PaginaMenu Consumos = new(
        "/Cirugias/Consumos", "Consumos", "El material, los medicamentos y la sangre que se usaron.", [Enfermeria]);

    private static readonly PaginaMenu Incidencias = new(
        "/Cirugias/Incidencias", "Incidencias", "Lo que haya pasado fuera de lo previsto.", [Cirujano, Anestesiologo, Enfermeria, Apoyo]);

    private static readonly PaginaMenu Nota = new(
        "/Cirugias/NotaPostoperatoria", "Nota postoperatoria", "El cirujano deja la nota de la cirugía terminada en Expediente.", [Cirujano]);

    private static readonly PaginaMenu Entrega = new(
        "/Cirugias/Entrega", "Entrega a recuperación", "Entregar al paciente a Piso con sus indicaciones.", [Enfermeria]);

    private static readonly PaginaMenu Salas = new("/Salas/Index", "Salas", "Las salas y su estado.", Todos);

    private static readonly PaginaMenu Acceso = new("/Salas/Acceso", "Acceso a sala", "Revisar si una persona puede entrar a una sala.", Todos);

    private static readonly PaginaMenu Bitacora = new(
        "/Salas/Bitacora", "Bitácora", "Limpiezas, esterilización y equipo.", [Jefe, Enfermeria, Limpieza]);

    private static readonly PaginaMenu Reposicion = new("/Salas/Reposicion", "Reposición", "Pedir material a Almacén.", [Jefe]);

    private static readonly PaginaMenu Programacion = new(
        "/Cirugias/Programacion", "Reprogramar o suspender", "Cambiar el horario de una cirugía, suspenderla o cancelarla.", [Jefe]);

    public static readonly List<EtapaMenu> Etapas =
    [
        new("Solicitudes y programa", [Solicitudes, Programa]),
        new("Antes de la cirugía", [Equipo, Verificacion]),
        new("Durante la cirugía", [CirugiaSegura, Anestesia, Sangre, Medicamentos, Imagen, Consumos, Incidencias]),
        new("Después de la cirugía", [Nota, Entrega]),
        new("Salas y almacén", [Salas, Acceso, Bitacora, Reposicion, Programacion]),
    ];

    /// <summary>Los pasos de una cirugía, en orden, desde que se programa hasta que el paciente sale.</summary>
    public static readonly List<PaginaMenu> Recorrido =
        [Solicitudes, Equipo, Verificacion, CirugiaSegura, Anestesia, Sangre, Medicamentos, Imagen, Consumos, Incidencias, Nota, Entrega];

    public static string NombreRol(string rol) => NombresRol.GetValueOrDefault(rol, rol);

    /// <summary>
    /// El siguiente paso es la página que sigue en el recorrido y que el rol puede usar. Sin folio, o
    /// cuando ya no le queda ninguna, es el programa del día.
    /// </summary>
    public static AvisoExito Aviso(string mensaje, string paginaActual, string? folio, ClaimsPrincipal usuario)
    {
        var posicion = Recorrido.FindIndex(p => p.Pagina == paginaActual);
        var pendientes = folio is null || posicion < 0 ? [] : Recorrido.Skip(posicion + 1).ToList();
        var siguiente = pendientes.Find(p => p.Permite(usuario));
        var inmediato = pendientes.FirstOrDefault();
        return new AvisoExito(mensaje, siguiente ?? Programa, siguiente is null ? null : folio, inmediato == siguiente ? null : inmediato);
    }

    /// <summary>El menú de la sesión: solo las páginas que su rol puede usar y las etapas que no quedan vacías.</summary>
    public static List<EtapaMenu> Para(ClaimsPrincipal usuario) =>
        Etapas.Select(e => e with { Paginas = e.Paginas.Where(p => p.Permite(usuario)).ToList() })
            .Where(e => e.Paginas.Count > 0)
            .ToList();
}
