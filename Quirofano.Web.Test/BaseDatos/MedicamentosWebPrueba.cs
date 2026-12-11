namespace Quirofano.Web.Test.BaseDatos;

/// <summary>Cirugías de prueba de la página de medicamentos (QX-22), cada escenario con la suya.</summary>
public static class MedicamentosWebPrueba
{
    public const string Sala = "SALA-WM22";

    /// <summary>En curso: se pide desde la página.</summary>
    public const string ParaPedir = "QX-W-2201";

    /// <summary>En curso: los rechazos no la cambian.</summary>
    public const string SinCambios = "QX-W-2202";

    public const string PacienteParaPedir = "0193a5b0-0000-7000-8000-00000000a201";
    public const string PacienteSinCambios = "0193a5b0-0000-7000-8000-00000000a202";
    public const string AnestesiologoUuid = "0193a5b0-0000-7000-8000-00000000a210";

    public const string Sql = $"""
        INSERT INTO salas (clave_sala, nombre, tipo, estado) VALUES ('{Sala}', 'Sala web de los medicamentos', 'GENERAL', 'DISPONIBLE');
        INSERT INTO solicitudes_cirugia (folio, modulo_origen, folio_referencia, paciente_uuid, procedimiento_id,
            diagnostico, cie10, tipo_cirugia, requiere_sangre, estado, fecha_solicitud)
        SELECT 'QX-SOL-' || v.folio, 'URG', 'REF-' || v.folio, v.paciente::uuid, p.id, 'Diagnóstico de prueba', 'K35.8',
               'URGENTE', false, 'PROGRAMADA', '2026-12-08T10:00:00'
        FROM (VALUES ('{ParaPedir}', '{PacienteParaPedir}'), ('{SinCambios}', '{PacienteSinCambios}')) AS v (folio, paciente)
        JOIN procedimientos p ON p.clave_procedimiento = 'PRC-001';
        INSERT INTO cirugias (folio, sala_id, estado, solicitud_id, inicio_programado, fin_programado)
        SELECT v.folio, sa.id, 'EN_CURSO', so.id, v.inicio::timestamp, v.inicio::timestamp + interval '1 hour'
        FROM (VALUES ('{ParaPedir}', '2027-04-02T08:00:00'), ('{SinCambios}', '2027-04-02T10:00:00')) AS v (folio, inicio)
        JOIN salas sa ON sa.clave_sala = '{Sala}'
        JOIN solicitudes_cirugia so ON so.folio = 'QX-SOL-' || v.folio;
        INSERT INTO equipo_quirurgico (cirugia_id, personal_uuid, rol, nombre_completo)
        SELECT id, '{AnestesiologoUuid}', 'ANESTESIOLOGO', 'Anestesiólogo web'
        FROM cirugias WHERE folio IN ('{ParaPedir}', '{SinCambios}');
        """;
}
