namespace Quirofano.Web.Test.BaseDatos;

/// <summary>Cirugías de prueba de la página de incidencias (QX-14), cada escenario con la suya.</summary>
public static class IncidenciasWebPrueba
{
    public const string Sala = "SALA-WI14";

    /// <summary>Se registra desde la página.</summary>
    public const string ParaRegistrar = "QX-W-1401";

    /// <summary>Los rechazos no la cambian.</summary>
    public const string SinCambios = "QX-W-1402";

    public const string AutorUuid = "0193a5b0-0000-7000-8000-00000000a140";
    public const string CirujanoUuid = "0193a5b0-0000-7000-8000-00000000a141";

    public const string Sql = $"""
        INSERT INTO salas (clave_sala, nombre, tipo, estado) VALUES ('{Sala}', 'Sala web de las incidencias', 'GENERAL', 'DISPONIBLE');
        INSERT INTO solicitudes_cirugia (folio, modulo_origen, folio_referencia, paciente_uuid, procedimiento_id,
            diagnostico, cie10, tipo_cirugia, requiere_sangre, estado, fecha_solicitud)
        SELECT 'QX-SOL-' || v.folio, 'URG', 'REF-' || v.folio, gen_random_uuid(), p.id, 'Diagnóstico de prueba', 'K35.8',
               'URGENTE', false, 'PROGRAMADA', '2026-12-08T10:00:00'
        FROM (VALUES ('{ParaRegistrar}'), ('{SinCambios}')) AS v (folio)
        JOIN procedimientos p ON p.clave_procedimiento = 'PRC-001';
        INSERT INTO cirugias (folio, sala_id, estado, solicitud_id, inicio_programado, fin_programado)
        SELECT v.folio, sa.id, 'EN_CURSO', so.id, v.inicio::timestamp, v.inicio::timestamp + interval '1 hour'
        FROM (VALUES ('{ParaRegistrar}', '2027-05-02T08:00:00'), ('{SinCambios}', '2027-05-02T10:00:00')) AS v (folio, inicio)
        JOIN salas sa ON sa.clave_sala = '{Sala}'
        JOIN solicitudes_cirugia so ON so.folio = 'QX-SOL-' || v.folio;
        INSERT INTO equipo_quirurgico (cirugia_id, personal_uuid, rol, nombre_completo)
        SELECT id, '{AutorUuid}', 'CIRCULANTE', 'Circulante web'
        FROM cirugias WHERE folio IN ('{ParaRegistrar}', '{SinCambios}');
        INSERT INTO equipo_quirurgico (cirugia_id, personal_uuid, rol, nombre_completo)
        SELECT id, '{CirujanoUuid}', 'CIRUJANO', 'Cirujano web de incidencias'
        FROM cirugias WHERE folio IN ('{ParaRegistrar}', '{SinCambios}');
        """;
}
