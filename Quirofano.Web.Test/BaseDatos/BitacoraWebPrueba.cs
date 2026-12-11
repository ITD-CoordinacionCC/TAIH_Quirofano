namespace Quirofano.Web.Test.BaseDatos;

/// <summary>Salas y acciones de prueba de la página de la bitácora (QX-15).</summary>
public static class BitacoraWebPrueba
{
    /// <summary>Disponible: la limpieza se registra desde la página.</summary>
    public const string SalaLimpieza = "SALA-WB15";

    /// <summary>En uso: la limpieza se rechaza.</summary>
    public const string SalaEnUso = "SALA-WC15";

    /// <summary>Disponible: el formulario sin token antifalsificación no la cambia.</summary>
    public const string SalaSinToken = "SALA-WD15";

    /// <summary>Sala de las acciones del reporte del 2026-11-20.</summary>
    public const string SalaReporte = "SALA-WE15";

    public const string FechaReporte = "2026-11-20";

    public const string Sql = $"""
        INSERT INTO salas (clave_sala, nombre, tipo, estado) VALUES
            ('{SalaLimpieza}', 'Sala web de bitácora 1', 'GENERAL', 'DISPONIBLE'),
            ('{SalaEnUso}', 'Sala web de bitácora 2', 'GENERAL', 'EN_USO'),
            ('{SalaSinToken}', 'Sala web de bitácora 3', 'GENERAL', 'DISPONIBLE'),
            ('{SalaReporte}', 'Sala web de bitácora 4', 'GENERAL', 'DISPONIBLE');
        INSERT INTO equipos_medicos (numero_inventario, clave_articulo, estado) VALUES ('INV-ALM-800001', 'ALM-EQ-MONITOR', 'FUERA_DE_SERVICIO');
        INSERT INTO bitacora_acciones (tipo, sala_id, clave_articulo, equipo_id, observaciones, estado_resultante, responsable, registrada_en)
        SELECT v.tipo, s.id, v.articulo, e.id, v.observaciones, v.estado, 'prueba-web-jefe', v.registrada::timestamp
        FROM (VALUES
            ('LIMPIEZA_A_FONDO', '{SalaReporte}', NULL, NULL, 'Derrame', 'EN_LIMPIEZA', '2026-11-20T07:15:00'),
            ('FALLA_EQUIPO', NULL, 'ALM-EQ-MONITOR', 'INV-ALM-800001', NULL, 'FUERA_DE_SERVICIO', '2026-11-20T08:40:00'),
            ('FIN_LIMPIEZA', '{SalaReporte}', NULL, NULL, NULL, 'DISPONIBLE', '2026-11-20T09:05:00'))
            AS v (tipo, sala, articulo, inventario, observaciones, estado, registrada)
        LEFT JOIN salas s ON s.clave_sala = v.sala
        LEFT JOIN equipos_medicos e ON e.numero_inventario = v.inventario;
        """;
}
