namespace Quirofano.Api.Test.BaseDatos;

/// <summary>
/// Escenario de salas para la emergencia (QX-21.2): todas las salas quedan fuera de servicio salvo
/// <see cref="SalaComodin"/>, la única disponible, que está ocupada del 1 al 5 de marzo de 2027. En
/// esos días no hay sala libre y las cirugías se recorren; después, la comodín está libre.
/// </summary>
public static class SalasOcupadasPrueba
{
    public const string BaseDatos = "quirofano_pruebas_sin_salas";
    public const string SalaComodin = "SALA-T21L";

    /// <summary>Emergencias que eligen una sala ocupada cuando la comodín está libre.</summary>
    public const string SalaConElectiva = "SALA-T21F";
    public const string SalaConEnCurso = "SALA-T21G";
    public const string EmergenciaSobreElectiva = "QX-SOL-T-2151";
    public const string EmergenciaSobreEnCurso = "QX-SOL-T-2161";
    public const string SolicitudElectiva = "QX-SOL-T-2152";
    public const string SolicitudEnCurso = "QX-SOL-T-2162";

    public const string Sql = $"""
        UPDATE salas SET estado = 'FUERA_DE_SERVICIO';
        INSERT INTO salas (clave_sala, nombre, tipo, estado) VALUES
            ('{SalaComodin}', 'Sala de prueba comodín', 'GENERAL', 'DISPONIBLE'),
            ('{SalaConElectiva}', 'Sala de prueba con electiva', 'GENERAL', 'FUERA_DE_SERVICIO'),
            ('{SalaConEnCurso}', 'Sala de prueba con cirugía en curso', 'GENERAL', 'FUERA_DE_SERVICIO');
        INSERT INTO solicitudes_cirugia (folio, modulo_origen, folio_referencia, paciente_uuid, procedimiento_id,
            diagnostico, cie10, tipo_cirugia, requiere_sangre, estado, fecha_solicitud)
        SELECT v.folio, 'CE', 'REF-' || right(v.folio, 4), ('0193a5b0-0000-7000-8000-00000000d' || right(v.folio, 3))::uuid, p.id,
               'Diagnóstico de prueba', 'K35.8', v.tipo, false, v.estado, '2026-12-09T09:00:00'
        FROM (VALUES
            ('QX-SOL-T-2150', 'ELECTIVA', 'PROGRAMADA'),
            ('{EmergenciaSobreElectiva}', 'EMERGENCIA', 'SOLICITADA'),
            ('{SolicitudElectiva}', 'ELECTIVA', 'PROGRAMADA'),
            ('{EmergenciaSobreEnCurso}', 'EMERGENCIA', 'SOLICITADA'),
            ('{SolicitudEnCurso}', 'ELECTIVA', 'PROGRAMADA')
        ) AS v (folio, tipo, estado)
        JOIN procedimientos p ON p.clave_procedimiento = 'PRC-001';
        INSERT INTO cirugias (folio, sala_id, estado, solicitud_id, inicio_programado, fin_programado)
        SELECT v.folio, sa.id, v.estado, so.id, v.inicio::timestamp, v.fin::timestamp
        FROM (VALUES
            ('QX-T-2150', '{SalaComodin}', 'PROGRAMADA', 'QX-SOL-T-2150', '2027-03-01T00:00:00', '2027-03-05T00:00:00'),
            ('QX-T-2152', '{SalaConElectiva}', 'PROGRAMADA', '{SolicitudElectiva}', '2027-03-08T09:00:00', '2027-03-08T10:00:00'),
            ('QX-T-2162', '{SalaConEnCurso}', 'EN_CURSO', '{SolicitudEnCurso}', '2027-03-09T09:00:00', '2027-03-09T10:00:00')
        ) AS v (folio, sala, estado, solicitud, inicio, fin)
        JOIN salas sa ON sa.clave_sala = v.sala
        JOIN solicitudes_cirugia so ON so.folio = v.solicitud;
        """;
}
