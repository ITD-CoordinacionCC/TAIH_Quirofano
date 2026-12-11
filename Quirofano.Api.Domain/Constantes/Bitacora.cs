namespace Quirofano.Api.Domain.Constantes;

/// <summary>Acciones de la bitácora del quirófano (QX-15). Iguales al CHECK de bitacora_acciones.tipo.</summary>
public static class Bitacora
{
    public const string LimpiezaRutina = "LIMPIEZA_RUTINA";
    public const string LimpiezaAFondo = "LIMPIEZA_A_FONDO";
    public const string FinLimpieza = "FIN_LIMPIEZA";
    public const string Esterilizacion = "ESTERILIZACION";
    public const string MantenimientoEquipo = "MANTENIMIENTO_EQUIPO";
    public const string FallaEquipo = "FALLA_EQUIPO";
    public const string FinMantenimiento = "FIN_MANTENIMIENTO";

    public static readonly List<string> Todas =
        [LimpiezaRutina, LimpiezaAFondo, FinLimpieza, Esterilizacion, MantenimientoEquipo, FallaEquipo, FinMantenimiento];

    /// <summary>Acciones sobre una sala: cambian su estado.</summary>
    public static readonly List<string> DeSala = [LimpiezaRutina, LimpiezaAFondo, FinLimpieza];

    /// <summary>Acciones sobre una pieza de equipo: cambian su estado.</summary>
    public static readonly List<string> DeEquipo = [MantenimientoEquipo, FallaEquipo, FinMantenimiento];

    /// <summary>Tipo de artículo de Almacén (ENV-013) que pide la esterilización y las acciones de equipo.</summary>
    public const string ArticuloInstrumental = "INSTRUMENTAL";
    public const string ArticuloEquipo = "EQUIPO";

    public const int ClaveArticuloMaxima = 30;
    public const int ObservacionesMaxima = 200;

    /// <summary>Número de inventario de Almacén: INV-ALM-000001.</summary>
    public const string FormatoInventario = "^INV-ALM-[0-9]{6}$";
}

/// <summary>Estados de una pieza de equipo (QX-15.4). Iguales al CHECK de equipos_medicos.estado.</summary>
public static class EstadosEquipo
{
    public const string Disponible = "DISPONIBLE";
    public const string EnMantenimiento = "EN_MANTENIMIENTO";
    public const string FueraDeServicio = "FUERA_DE_SERVICIO";
}
