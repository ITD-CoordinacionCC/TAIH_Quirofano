using System.Security.Claims;

namespace Quirofano.Web.Models;

public enum SituacionPaso
{
    Hecho,
    Siguiente,
    Pendiente,
}

/// <summary>Un paso de la cirugía: quién lo hace, si el usuario de la sesión puede y cómo va.</summary>
public sealed record PasoCirugia(string Nombre, PaginaMenu Pagina, string Quien, bool Puede, SituacionPaso Situacion);

/// <summary>
/// Lo que sigue en una cirugía según su estado y lo que le falta, para el usuario de la sesión.
/// Solo decide qué se muestra; la API revisa quién puede hacer cada acción.
/// </summary>
public sealed class GuiaCirugia
{
    /// <summary>Rol null: el paso es del encargado de la verificación, no de un rol.</summary>
    private sealed record Definicion(string Nombre, string Estado, PaginaMenu Pagina, string? Rol, Func<FichaCirugiaModel, bool> Hecho);

    private sealed record Opcion(PaginaMenu Pagina, Func<FichaCirugiaModel, bool> Disponible);

    private static readonly List<Definicion> Definiciones =
    [
        new("Asignar el equipo", Constantes.EstadoProgramada, Navegacion.Equipo, Constantes.RolJefe,
            f => Constantes.RolesEquipoNecesarios.TrueForAll(f.Avance.RolesEquipo.Contains)),
        new("Asignar al encargado de la verificación", Constantes.EstadoProgramada, Navegacion.Verificacion, Constantes.RolJefe,
            f => f.Avance.Encargado is not null),
        new("Verificación preoperatoria", Constantes.EstadoProgramada, Navegacion.Verificacion, null,
            f => f.Avance.ResultadoVerificacion == Constantes.ResultadoApta),
        Fase("Fase de entrada", Constantes.EstadoEnPreparacion, "ENTRADA"),
        Fase("Pausa quirúrgica", Constantes.EstadoEnPreparacion, "PAUSA_QUIRURGICA"),
        new("Conteo de gasas e instrumental", Constantes.EstadoEnCurso, Navegacion.CirugiaSegura, Constantes.RolEnfermeria,
            f => f.Avance.ConteoRegistrado),
        Fase("Fase de salida", Constantes.EstadoEnCurso, "SALIDA"),
        new("Terminar la cirugía", Constantes.EstadoEnCurso, Navegacion.CirugiaSegura, Constantes.RolEnfermeria,
            f => f.Estado == Constantes.EstadoTerminada),
        new("Nota postoperatoria", Constantes.EstadoTerminada, Navegacion.Nota, Constantes.RolCirujano, f => f.Avance.NotaRegistrada),
        new("Entrega a recuperación", Constantes.EstadoTerminada, Navegacion.Entrega, Constantes.RolEnfermeria, f => f.Avance.EntregaRegistrada),
    ];

    private static readonly List<Opcion> Opciones =
    [
        new(Navegacion.Medicamentos, f => Constantes.EstadosDeMedicamentos.Contains(f.Estado)
            || (f.Estado == Constantes.EstadoProgramada && f.Avance.ResultadoVerificacion == Constantes.ResultadoApta)),
        new(Navegacion.Imagen, EnCurso),
        new(Navegacion.Sangre, EnCurso),
        new(Navegacion.Anestesia, f => EnCurso(f) && !f.Avance.AnestesiaRegistrada),
        new(Navegacion.Consumos, f => Constantes.EstadosConsumo.Contains(f.Estado)),
        new(Navegacion.Incidencias, _ => true),
    ];

    public GuiaCirugia(FichaCirugiaModel ficha, ClaimsPrincipal usuario)
    {
        Ficha = ficha;
        var actual = Definiciones.Find(d => d.Estado == ficha.Estado && !d.Hecho(ficha));
        Pasos = Definiciones.ConvertAll(d => new PasoCirugia(
            d.Nombre, d.Pagina, Quien(d, ficha), Puede(d, ficha, usuario), Situacion(d, ficha, actual)));
        Opcionales = Opciones.Where(o => o.Pagina.Permite(usuario) && o.Disponible(ficha)).Select(o => o.Pagina).ToList();
    }

    public FichaCirugiaModel Ficha { get; }

    public List<PasoCirugia> Pasos { get; }

    /// <summary>Las acciones que no son obligatorias y que el usuario puede hacer en este estado.</summary>
    public List<PaginaMenu> Opcionales { get; }

    public PasoCirugia? Siguiente => Pasos.Find(p => p.Situacion == SituacionPaso.Siguiente);

    /// <summary>Suspendida o cancelada: no tiene siguiente paso.</summary>
    public bool Detenida => Constantes.EstadosDetenidos.Contains(Ficha.Estado);

    private static bool EnCurso(FichaCirugiaModel ficha) => ficha.Estado == Constantes.EstadoEnCurso;

    private static Definicion Fase(string nombre, string estado, string fase) =>
        new(nombre, estado, Navegacion.CirugiaSegura, Constantes.RolEnfermeria, f => f.Avance.Fases.Contains(fase));

    private static string Quien(Definicion definicion, FichaCirugiaModel ficha) => definicion.Rol is { } rol
        ? Navegacion.NombreRol(rol)
        : $"El encargado de la verificación{(ficha.Avance.Encargado is { } encargado ? $" ({encargado})" : string.Empty)}";

    private static bool Puede(Definicion definicion, FichaCirugiaModel ficha, ClaimsPrincipal usuario) => definicion.Rol is { } rol
        ? usuario.IsInRole(rol)
        : usuario.Identity!.Name == ficha.Avance.Encargado;

    private static SituacionPaso Situacion(Definicion definicion, FichaCirugiaModel ficha, Definicion? actual)
    {
        if (definicion.Hecho(ficha))
        {
            return SituacionPaso.Hecho;
        }

        return definicion == actual ? SituacionPaso.Siguiente : SituacionPaso.Pendiente;
    }
}
