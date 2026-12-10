namespace Quirofano.Web.Test.BaseDatos;

/// <summary>Cirugías de prueba de la página de la nota postoperatoria (QX-09), cada escenario con la suya.</summary>
public static class NotaWebPrueba
{
    public const string Sala = "SALA-WN09";

    /// <summary>Terminada, con su conteo correcto: se registra desde la página.</summary>
    public const string ParaRegistrar = "QX-W-0901";

    /// <summary>Terminada, con su conteo correcto: los rechazos no la cambian.</summary>
    public const string SinCambios = "QX-W-0902";

    /// <summary>En curso, con una gasa faltante en el conteo: todavía no lleva nota.</summary>
    public const string EnCurso = "QX-W-0903";

    /// <summary>Programada, sin conteo.</summary>
    public const string Programada = "QX-W-0904";

    public const string CirujanoUuid = "0193a5b0-0000-7000-8000-00000000a091";
    public const string NombreCirujano = "Cirujano web";

    public const string Sql = $"""
        INSERT INTO salas (clave_sala, nombre, tipo, estado) VALUES ('{Sala}', 'Sala web de la nota', 'GENERAL', 'DISPONIBLE');
        INSERT INTO solicitudes_cirugia (folio, modulo_origen, folio_referencia, paciente_uuid, procedimiento_id,
            diagnostico, cie10, tipo_cirugia, requiere_sangre, estado, fecha_solicitud)
        SELECT 'QX-SOL-' || v.folio, 'CE', 'REF-' || v.folio, gen_random_uuid(), p.id, 'Diagnóstico de prueba', 'K35.8',
               'ELECTIVA', false, 'PROGRAMADA', '2026-12-08T10:00:00'
        FROM (VALUES ('{ParaRegistrar}'), ('{SinCambios}'), ('{EnCurso}'), ('{Programada}')) AS v (folio)
        JOIN procedimientos p ON p.clave_procedimiento = 'PRC-001';
        INSERT INTO cirugias (folio, sala_id, estado, solicitud_id, inicio_programado, fin_programado)
        SELECT v.folio, sa.id, v.estado, so.id, v.inicio::timestamp, v.inicio::timestamp + interval '1 hour'
        FROM (VALUES ('{ParaRegistrar}', 'TERMINADA', '2026-12-09T08:00:00'),
                     ('{SinCambios}', 'TERMINADA', '2026-12-09T10:00:00'),
                     ('{EnCurso}', 'EN_CURSO', '2026-12-10T01:00:00'),
                     ('{Programada}', 'PROGRAMADA', '2026-12-23T12:00:00')) AS v (folio, estado, inicio)
        JOIN salas sa ON sa.clave_sala = '{Sala}'
        JOIN solicitudes_cirugia so ON so.folio = 'QX-SOL-' || v.folio;
        INSERT INTO equipo_quirurgico (cirugia_id, personal_uuid, rol, nombre_completo)
        SELECT c.id, '{CirujanoUuid}', 'CIRUJANO', '{NombreCirujano}'
        FROM cirugias c
        WHERE c.folio LIKE 'QX-W-09%';
        INSERT INTO conteos_quirurgicos (cirugia_id, gasas_entregadas, gasas_contadas, instrumental_entregado,
            instrumental_contado, instrumental_no_utilizado, responsable, registrado_en)
        SELECT c.id, 20, v.gasas, 40, 40, 6, 'prueba-web-conteo', '2026-12-09T23:00:00'
        FROM (VALUES ('{ParaRegistrar}', 20), ('{SinCambios}', 20), ('{EnCurso}', 19)) AS v (folio, gasas)
        JOIN cirugias c ON c.folio = v.folio;
        """;
}
