namespace Quirofano.Web.Test.BaseDatos;

/// <summary>Salas, cirugía y equipo de prueba de la Web (QX-01). SALA-01 a SALA-05 vienen de los datos iniciales.</summary>
public static class SalasWebPrueba
{
    public const string ParaEstado = "SALA-W01";
    public const string ConCirugia = "SALA-W02";
    public const string Folio = "QX-W-0001";
    public const string PersonalAsignado = "0193a5b0-0000-7000-8000-0000000000a1";
    public const string PersonalSinAsignar = "0193a5b0-0000-7000-8000-0000000000a2";

    public const string Sql = $"""
        INSERT INTO salas (clave_sala, nombre, tipo, estado) VALUES
            ('{ParaEstado}', 'Sala web para estados', 'GENERAL', 'DISPONIBLE'),
            ('{ConCirugia}', 'Sala web con cirugía', 'URGENCIAS', 'EN_USO');
        INSERT INTO solicitudes_cirugia (folio, modulo_origen, folio_referencia, paciente_uuid, procedimiento_id,
            diagnostico, cie10, tipo_cirugia, requiere_sangre, estado, fecha_solicitud)
        SELECT 'QX-SOL-W-0001', 'URG', 'URG-W-0000', gen_random_uuid(), id, 'Diagnóstico de prueba', 'K35.8', 'URGENTE', false,
               'PROGRAMADA', '2026-12-09T22:00:00'
        FROM procedimientos WHERE clave_procedimiento = 'PRC-001';
        INSERT INTO cirugias (folio, sala_id, estado, solicitud_id, inicio_programado, fin_programado)
        SELECT '{Folio}', sa.id, 'EN_CURSO', so.id, '2026-12-10T01:00:00', '2026-12-10T03:00:00'
        FROM salas sa, solicitudes_cirugia so
        WHERE sa.clave_sala = '{ConCirugia}' AND so.folio = 'QX-SOL-W-0001';
        INSERT INTO equipo_quirurgico (cirugia_id, personal_uuid, rol, nombre_completo)
            SELECT id, '{PersonalAsignado}', 'CIRUJANO', 'Persona de prueba' FROM cirugias WHERE folio = '{Folio}';
        """;
}
