namespace Quirofano.Web.Test.BaseDatos;

/// <summary>Cirugías de prueba de la página del registro anestésico (QX-08), cada escenario con la suya.</summary>
public static class AnestesiaWebPrueba
{
    public const string Sala = "SALA-WA08";

    /// <summary>En curso: se registra desde la página.</summary>
    public const string ParaRegistrar = "QX-W-0801";

    /// <summary>En curso: los rechazos no la cambian.</summary>
    public const string SinCambios = "QX-W-0802";

    /// <summary>Programada: todavía no se registra.</summary>
    public const string Programada = "QX-W-0803";

    public const string AnestesiologoUuid = "0193a5b0-0000-7000-8000-00000000a081";
    public const string NombreAnestesiologo = "Anestesiólogo web";

    public const string Sql = $"""
        INSERT INTO salas (clave_sala, nombre, tipo, estado) VALUES ('{Sala}', 'Sala web de la anestesia', 'GENERAL', 'DISPONIBLE');
        INSERT INTO solicitudes_cirugia (folio, modulo_origen, folio_referencia, paciente_uuid, procedimiento_id,
            diagnostico, cie10, tipo_cirugia, requiere_sangre, estado, fecha_solicitud)
        SELECT 'QX-SOL-' || v.folio, 'CE', 'REF-' || v.folio, gen_random_uuid(), p.id, 'Diagnóstico de prueba', 'K35.8',
               'ELECTIVA', false, 'PROGRAMADA', '2026-12-08T10:00:00'
        FROM (VALUES ('{ParaRegistrar}'), ('{SinCambios}'), ('{Programada}')) AS v (folio)
        JOIN procedimientos p ON p.clave_procedimiento = 'PRC-001';
        INSERT INTO cirugias (folio, sala_id, estado, solicitud_id, inicio_programado, fin_programado)
        SELECT v.folio, sa.id, v.estado, so.id, v.inicio::timestamp, v.inicio::timestamp + interval '1 hour'
        FROM (VALUES ('{ParaRegistrar}', 'EN_CURSO', '2026-12-10T08:00:00'),
                     ('{SinCambios}', 'EN_CURSO', '2026-12-10T09:00:00'),
                     ('{Programada}', 'PROGRAMADA', '2026-12-23T10:00:00')) AS v (folio, estado, inicio)
        JOIN salas sa ON sa.clave_sala = '{Sala}'
        JOIN solicitudes_cirugia so ON so.folio = 'QX-SOL-' || v.folio;
        INSERT INTO equipo_quirurgico (cirugia_id, personal_uuid, rol, nombre_completo)
        SELECT c.id, '{AnestesiologoUuid}', 'ANESTESIOLOGO', '{NombreAnestesiologo}'
        FROM cirugias c
        WHERE c.folio LIKE 'QX-W-08%';
        """;
}
