using System.Globalization;
using System.Text.RegularExpressions;
using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Domain.dtos.requests;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Domain.Entidades;
using Quirofano.Api.Domain.POCOS;
using Quirofano.Api.Presenters.Resultados;

namespace Quirofano.Api.Presenters.Commands;

/// <summary>Reglas de la bitácora del quirófano (QX-15).</summary>
public static partial class ReglasBitacora
{
    /// <summary>Estado de una pieza de equipo que todavía no entra a la bitácora; no se guarda.</summary>
    public const string SinRegistro = "SIN_REGISTRO";

    private const int ClaveSalaMaxima = 10;

    /// <summary>Quién registra cada acción (equipo.md "Roles"): limpieza las limpiezas, enfermería la esterilización y el jefe todas.</summary>
    private static readonly Dictionary<string, List<string>> RolesPorAccion = new()
    {
        [Bitacora.LimpiezaRutina] = [Roles.Limpieza, Roles.Jefe],
        [Bitacora.LimpiezaAFondo] = [Roles.Limpieza, Roles.Jefe],
        [Bitacora.FinLimpieza] = [Roles.Limpieza, Roles.Jefe],
        [Bitacora.Esterilizacion] = [Roles.Enfermeria, Roles.Jefe],
        [Bitacora.MantenimientoEquipo] = [Roles.Jefe],
        [Bitacora.FallaEquipo] = [Roles.Jefe],
        [Bitacora.FinMantenimiento] = [Roles.Jefe],
    };

    /// <summary>QX-15.4: desde qué estados se admite la acción y en cuál deja a la sala o al equipo.</summary>
    private static readonly Dictionary<string, (List<string> Desde, string Nuevo)> Transiciones = new()
    {
        [Bitacora.LimpiezaRutina] = ([EstadosSala.Disponible, EstadosSala.EnLimpieza], EstadosSala.EnLimpieza),
        [Bitacora.LimpiezaAFondo] = ([EstadosSala.Disponible, EstadosSala.EnLimpieza], EstadosSala.EnLimpieza),
        [Bitacora.FinLimpieza] = ([EstadosSala.EnLimpieza], EstadosSala.Disponible),
        [Bitacora.MantenimientoEquipo] = ([SinRegistro, EstadosEquipo.Disponible, EstadosEquipo.FueraDeServicio], EstadosEquipo.EnMantenimiento),
        [Bitacora.FallaEquipo] = ([SinRegistro, EstadosEquipo.Disponible, EstadosEquipo.EnMantenimiento], EstadosEquipo.FueraDeServicio),
        [Bitacora.FinMantenimiento] = ([EstadosEquipo.EnMantenimiento, EstadosEquipo.FueraDeServicio], EstadosEquipo.Disponible),
    };

    /// <summary>QX-15.3: un tipo del catálogo con los datos que pide, y observaciones de hasta 200 caracteres.</summary>
    public static List<ErrorResultado> Validar(RegistrarAccionBitacoraRequest datos)
    {
        var tipo = datos.Tipo ?? string.Empty;
        var reglas = new List<(bool Falla, string Mensaje)>
        {
            (!Bitacora.Todas.Contains(tipo), Mensajes.TipoAccionBitacoraInvalido),
            (Bitacora.DeSala.Contains(tipo) && TextoInvalido(datos.ClaveSala, ClaveSalaMaxima), Mensajes.FaltaSalaBitacora),
            (LlevaArticulo(tipo) && TextoInvalido(datos.ClaveArticulo, Bitacora.ClaveArticuloMaxima), Mensajes.FaltaArticuloBitacora),
            (Bitacora.DeEquipo.Contains(tipo) && !Inventario().IsMatch(datos.NumeroInventario ?? string.Empty), Mensajes.NumeroInventarioInvalido),
            (datos.Observaciones is { Length: > Bitacora.ObservacionesMaxima }, Mensajes.ObservacionesBitacoraInvalidas),
        };
        return reglas.Where(r => r.Falla).Select(r => new ErrorResultado(CodigosError.AccionBitacoraInvalida, r.Mensaje)).ToList();
    }

    public static bool LlevaArticulo(string tipo) => tipo == Bitacora.Esterilizacion || Bitacora.DeEquipo.Contains(tipo);

    /// <summary>El tipo de artículo de Almacén que pide la acción.</summary>
    public static string TipoArticulo(string tipo) =>
        tipo == Bitacora.Esterilizacion ? Bitacora.ArticuloInstrumental : Bitacora.ArticuloEquipo;

    public static Resultado<AccionBitacoraResponse>? ValidarRol(List<string> roles, string tipo) =>
        RolesPorAccion[tipo].Exists(roles.Contains)
            ? null
            : ReglasCirugiaSegura.Falla<AccionBitacoraResponse>(TipoFalla.Prohibido, CodigosError.SinPermiso, Mensajes.RolNoRegistraAccion, string.Join(", ", roles), tipo);

    /// <summary>QX-15.2: el artículo existe en Almacén y es del tipo que pide la acción.</summary>
    public static Resultado<AccionBitacoraResponse>? ValidarArticulo(RespuestaModulo<ArticuloAlmacen> articulo, string claveArticulo, string tipo) =>
        (articulo.Respondio, articulo.Valor) switch
        {
            (false, _) => ReglasCirugiaSegura.Falla<AccionBitacoraResponse>(
                TipoFalla.ServicioExterno, CodigosError.AlmacenNoDisponible, Mensajes.AlmacenNoRespondioArticulo),
            (_, null) => ReglasCirugiaSegura.Falla<AccionBitacoraResponse>(
                TipoFalla.NoEncontrado, CodigosError.ArticuloNoEncontrado, Mensajes.ArticuloNoEncontrado, claveArticulo),
            (_, { } encontrado) when encontrado.Tipo != TipoArticulo(tipo) => ReglasCirugiaSegura.Falla<AccionBitacoraResponse>(
                TipoFalla.Validacion, CodigosError.ArticuloTipoInvalido, Mensajes.ArticuloTipoInvalido, claveArticulo, encontrado.Tipo, tipo, TipoArticulo(tipo)),
            _ => null,
        };

    /// <summary>La acción como se guarda, sin la sala ni el equipo, que se ponen al aplicarla.</summary>
    public static AccionBitacora Accion(RegistrarAccionBitacoraRequest datos, string usuario, DateTime ahora) => new()
    {
        Clave = Guid.CreateVersion7(),
        Tipo = datos.Tipo!,
        ClaveArticulo = LlevaArticulo(datos.Tipo!) ? datos.ClaveArticulo!.Trim() : null,
        Observaciones = string.IsNullOrWhiteSpace(datos.Observaciones) ? null : datos.Observaciones.Trim(),
        Responsable = usuario,
        RegistradaEn = ahora,
    };

    /// <summary>El estado en que queda la sala, o el rechazo: QX-15.5 impide limpiar una sala en uso.</summary>
    public static (string? Nuevo, Resultado<AccionBitacoraResponse>? Rechazo) TransicionSala(string claveSala, string estado, string tipo)
    {
        var (desde, nuevo) = Transiciones[tipo];
        return (desde.Contains(estado), estado == EstadosSala.EnUso) switch
        {
            (true, _) => (nuevo, null),
            (_, true) => (null, ReglasCirugiaSegura.Falla<AccionBitacoraResponse>(
                TipoFalla.Conflicto, CodigosError.SalaEnUso, Mensajes.SalaEnUso, claveSala)),
            _ => (null, ReglasCirugiaSegura.Falla<AccionBitacoraResponse>(
                TipoFalla.Conflicto, CodigosError.EstadoSalaNoPermiteAccion, Mensajes.EstadoSalaNoPermiteAccion, claveSala, estado, tipo)),
        };
    }

    /// <summary>El estado en que queda el equipo, o el rechazo si es de otro artículo o su estado no admite la acción.</summary>
    public static (string? Nuevo, Resultado<AccionBitacoraResponse>? Rechazo) TransicionEquipo(
        EquipoMedico? equipo, string numeroInventario, string claveArticulo, string tipo)
    {
        var (desde, nuevo) = Transiciones[tipo];
        var estado = equipo?.Estado ?? SinRegistro;
        return (equipo is null || equipo.ClaveArticulo == claveArticulo, desde.Contains(estado)) switch
        {
            (false, _) => (null, ReglasCirugiaSegura.Falla<AccionBitacoraResponse>(
                TipoFalla.Validacion, CodigosError.AccionBitacoraInvalida, Mensajes.EquipoDeOtroArticulo, numeroInventario, equipo!.ClaveArticulo, claveArticulo)),
            (_, false) => (null, ReglasCirugiaSegura.Falla<AccionBitacoraResponse>(
                TipoFalla.Conflicto, CodigosError.EstadoEquipoNoPermiteAccion, Mensajes.EstadoEquipoNoPermiteAccion, numeroInventario, estado, tipo)),
            _ => (nuevo, null),
        };
    }

    public static AccionBitacoraResponse ARespuesta(AccionBitacora accion, string? claveSala, string? numeroInventario) => new(
        accion.Clave, accion.Tipo, claveSala, accion.ClaveArticulo, numeroInventario, accion.Observaciones,
        accion.EstadoResultante, accion.Responsable, accion.RegistradaEn);

    public static AccionBitacoraResponse ARespuesta(AccionBitacoraRegistrada accion) => new(
        accion.Clave, accion.Tipo, accion.ClaveSala, accion.ClaveArticulo, accion.NumeroInventario, accion.Observaciones,
        accion.EstadoResultante, accion.Responsable, accion.RegistradaEn);

    /// <summary>QX-15.6: la fecha como yyyy-MM-dd; la sala, el equipo y el tipo, si se piden, válidos.</summary>
    public static (FiltroBitacora? Filtro, List<ErrorResultado> Errores) ValidarFiltro(string fecha, string? claveSala, string? equipo, string? tipo)
    {
        var valida = DateOnly.TryParseExact(fecha, ProgramaQuirurgico.FormatoFecha, CultureInfo.InvariantCulture, DateTimeStyles.None, out var dia);
        var reglas = new List<(bool Falla, string Codigo, string Mensaje)>
        {
            (!valida, CodigosError.FechaInvalida, Mensajes.FechaInvalida),
            (claveSala is { Length: > ClaveSalaMaxima }, CodigosError.FiltroBitacoraInvalido, Mensajes.FiltroSalaInvalido),
            (equipo is { Length: > Bitacora.ClaveArticuloMaxima }, CodigosError.FiltroBitacoraInvalido, Mensajes.FiltroEquipoInvalido),
            (tipo is not null && !Bitacora.Todas.Contains(tipo), CodigosError.FiltroBitacoraInvalido, Mensajes.FiltroTipoBitacoraInvalido),
        };
        var errores = reglas.Where(r => r.Falla).Select(r => new ErrorResultado(r.Codigo, r.Mensaje)).ToList();
        return (errores.Count == 0 ? new FiltroBitacora(dia, claveSala, equipo, tipo) : null, errores);
    }

    private static bool TextoInvalido(string? texto, int maximo) => string.IsNullOrWhiteSpace(texto) || texto.Trim().Length > maximo;

    [GeneratedRegex(Bitacora.FormatoInventario)]
    private static partial Regex Inventario();
}
