namespace Quirofano.Api.Test.BaseDatos;

/// <summary>Salas, equipos y acciones de prueba de la bitácora (QX-15). Cada sala la usa un solo escenario.</summary>
public static class BitacoraPrueba
{
    /// <summary>Disponible: la limpieza de rutina la deja en limpieza (QX-15.1).</summary>
    public const string SalaLimpieza = "SALA-T31";

    /// <summary>Disponible: limpieza a fondo, fin de limpieza y un segundo fin que se rechaza (QX-15.4).</summary>
    public const string SalaCiclo = "SALA-T32";

    /// <summary>En uso: no se puede limpiar (QX-15.5).</summary>
    public const string SalaEnUso = "SALA-T33";

    /// <summary>Disponible: el guardado falla a mitad y la sala sigue disponible.</summary>
    public const string SalaRollback = "SALA-T34";

    /// <summary>Fuera de servicio: no admite limpieza; la usan los rechazos, que no deben guardar nada.</summary>
    public const string SalaRechazos = "SALA-T35";

    /// <summary>Sala de las acciones del reporte del 2026-11-15 (QX-15.6).</summary>
    public const string SalaReporte = "SALA-T36";

    public const string FechaReporte = "2026-11-15";

    /// <summary>Pieza que se registra con el mantenimiento (QX-15.1).</summary>
    public const string InventarioNuevo = "INV-ALM-900001";

    /// <summary>Pieza del ciclo de falla, mantenimiento y fin (QX-15.4).</summary>
    public const string InventarioCiclo = "INV-ALM-900002";

    /// <summary>Lámpara del reporte, disponible.</summary>
    public const string InventarioReporte = "INV-ALM-900010";

    public const string Sql = $"""
        INSERT INTO salas (clave_sala, nombre, tipo, estado) VALUES
            ('{SalaLimpieza}', 'Sala de bitácora 1', 'GENERAL', 'DISPONIBLE'),
            ('{SalaCiclo}', 'Sala de bitácora 2', 'GENERAL', 'DISPONIBLE'),
            ('{SalaEnUso}', 'Sala de bitácora 3', 'GENERAL', 'EN_USO'),
            ('{SalaRollback}', 'Sala de bitácora 4', 'GENERAL', 'DISPONIBLE'),
            ('{SalaRechazos}', 'Sala de bitácora 5', 'GENERAL', 'FUERA_DE_SERVICIO'),
            ('{SalaReporte}', 'Sala de bitácora 6', 'GENERAL', 'DISPONIBLE');
        INSERT INTO equipos_medicos (numero_inventario, clave_articulo, estado) VALUES
            ('{InventarioReporte}', 'ALM-EQ-LAMPARA', 'DISPONIBLE');
        INSERT INTO bitacora_acciones (tipo, sala_id, clave_articulo, equipo_id, observaciones, estado_resultante, responsable, registrada_en)
        SELECT v.tipo, s.id, v.articulo, e.id, v.observaciones, v.estado, v.responsable, v.registrada::timestamp
        FROM (VALUES
            ('LIMPIEZA_RUTINA', '{SalaReporte}', NULL, NULL, NULL, 'EN_LIMPIEZA', 'prueba-limpieza', '2026-11-15T07:00:00'),
            ('ESTERILIZACION', NULL, 'ALM-SET-ORTO-01', NULL, 'Autoclave 2', NULL, 'prueba-enfermeria', '2026-11-15T08:30:00'),
            ('FIN_LIMPIEZA', '{SalaReporte}', NULL, NULL, NULL, 'DISPONIBLE', 'prueba-limpieza', '2026-11-15T09:00:00'),
            ('MANTENIMIENTO_EQUIPO', NULL, 'ALM-EQ-LAMPARA', '{InventarioReporte}', NULL, 'EN_MANTENIMIENTO', 'prueba-jefe', '2026-11-15T10:00:00'),
            ('FIN_MANTENIMIENTO', NULL, 'ALM-EQ-LAMPARA', '{InventarioReporte}', NULL, 'DISPONIBLE', 'prueba-jefe', '2026-11-15T12:00:00'),
            ('LIMPIEZA_RUTINA', '{SalaReporte}', NULL, NULL, NULL, 'EN_LIMPIEZA', 'prueba-limpieza', '2026-11-16T00:00:00'))
            AS v (tipo, sala, articulo, inventario, observaciones, estado, responsable, registrada)
        LEFT JOIN salas s ON s.clave_sala = v.sala
        LEFT JOIN equipos_medicos e ON e.numero_inventario = v.inventario;
        """;
}
