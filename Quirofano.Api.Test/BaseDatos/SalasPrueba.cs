namespace Quirofano.Api.Test.BaseDatos;

/// <summary>
/// Salas, cirugías y equipo de prueba (QX-01). Cada escenario usa su propia sala o persona, para
/// que el orden de las pruebas no importe. Las salas SALA-01 a SALA-05 vienen de los datos
/// iniciales (003_datos_iniciales.sql).
/// </summary>
public static class SalasPrueba
{
    public const string ParaEstado = "SALA-T01";
    public const string ConCirugia = "SALA-T02";
    public const string SinCambios = "SALA-T03";
    public const string EstadoSinCambios = "EN_MANTENIMIENTO";
    public const string FolioEnCurso = "QX-T-0001";
    public const string FolioEnPreparacion = "QX-T-0003";

    /// <summary>Asignado a QX-T-0001, en curso en SALA-T02.</summary>
    public const string PersonalEnCurso = "0193a5b0-0000-7000-8000-000000000001";

    /// <summary>Sin asignación en ninguna cirugía.</summary>
    public const string PersonalSinAsignar = "0193a5b0-0000-7000-8000-000000000002";

    /// <summary>Asignado a QX-T-0002, ya terminada, en SALA-T02.</summary>
    public const string PersonalCirugiaTerminada = "0193a5b0-0000-7000-8000-000000000003";

    /// <summary>Asignado a QX-T-0003, en preparación en SALA-T03 (no en SALA-T02).</summary>
    public const string PersonalEnPreparacion = "0193a5b0-0000-7000-8000-000000000004";

    public const string Sql = $"""
        INSERT INTO salas (clave_sala, nombre, tipo, estado) VALUES
            ('{ParaEstado}', 'Sala de prueba para estados', 'GENERAL', 'DISPONIBLE'),
            ('{ConCirugia}', 'Sala de prueba con cirugía', 'URGENCIAS', 'EN_USO'),
            ('{SinCambios}', 'Sala de prueba sin cambios', 'GENERAL', '{EstadoSinCambios}');
        INSERT INTO solicitudes_cirugia (folio, modulo_origen, folio_referencia, paciente_uuid, procedimiento_id,
            diagnostico, cie10, tipo_cirugia, requiere_sangre, estado, fecha_solicitud)
        SELECT v.folio, 'CE', v.folio, gen_random_uuid(), p.id, 'Diagnóstico de prueba', 'K35.8', 'ELECTIVA', false,
               'PROGRAMADA', '2026-12-08T10:00:00'
        FROM (VALUES ('QX-SOL-T-0001'), ('QX-SOL-T-0002'), ('QX-SOL-T-0003')) AS v (folio)
        CROSS JOIN procedimientos p
        WHERE p.clave_procedimiento = 'PRC-001';
        INSERT INTO cirugias (folio, sala_id, estado, solicitud_id, inicio_programado, fin_programado)
        SELECT v.folio, sa.id, v.estado, so.id, v.inicio::timestamp, v.fin::timestamp
        FROM (VALUES
            ('{FolioEnCurso}', '{ConCirugia}', 'EN_CURSO', 'QX-SOL-T-0001', '2026-12-10T01:00:00', '2026-12-10T03:00:00'),
            ('QX-T-0002', '{ConCirugia}', 'TERMINADA', 'QX-SOL-T-0002', '2026-12-09T10:00:00', '2026-12-09T11:00:00'),
            ('{FolioEnPreparacion}', '{SinCambios}', 'EN_PREPARACION', 'QX-SOL-T-0003', '2026-12-10T03:00:00', '2026-12-10T04:00:00')
        ) AS v (folio, sala, estado, solicitud, inicio, fin)
        JOIN salas sa ON sa.clave_sala = v.sala
        JOIN solicitudes_cirugia so ON so.folio = v.solicitud;
        INSERT INTO equipo_quirurgico (cirugia_id, personal_uuid, rol, nombre_completo)
            SELECT id, '{PersonalEnCurso}', 'CIRUJANO', 'Persona de prueba' FROM cirugias WHERE folio = '{FolioEnCurso}';
        INSERT INTO equipo_quirurgico (cirugia_id, personal_uuid, rol, nombre_completo)
            SELECT id, '{PersonalCirugiaTerminada}', 'CIRUJANO', 'Persona de prueba' FROM cirugias WHERE folio = 'QX-T-0002';
        INSERT INTO equipo_quirurgico (cirugia_id, personal_uuid, rol, nombre_completo)
            SELECT id, '{PersonalEnPreparacion}', 'CIRUJANO', 'Persona de prueba' FROM cirugias WHERE folio = '{FolioEnPreparacion}';
        """;
}
