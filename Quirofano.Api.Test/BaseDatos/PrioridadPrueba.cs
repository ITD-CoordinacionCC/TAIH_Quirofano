namespace Quirofano.Api.Test.BaseDatos;

/// <summary>
/// Solicitudes y cirugías de prueba de la prioridad y el retraso por emergencia (QX-21). Cada
/// escenario usa su propia sala y su propio día de marzo de 2027, que ninguna otra prueba ocupa.
/// </summary>
public static class PrioridadPrueba
{
    /// <summary>QX-21.1: una solicitud pendiente por cada hoja del árbol, y una sin edad ni embarazo.</summary>
    public const string EmergenciaEmbarazada = "QX-SOL-T-2101";
    public const string Emergencia = "QX-SOL-T-2102";
    public const string UrgenteEmbarazada = "QX-SOL-T-2103";
    public const string UrgenteMenor = "QX-SOL-T-2104";
    public const string UrgenteMayor = "QX-SOL-T-2105";
    public const string UrgenteSinDato = "QX-SOL-T-2106";
    public const string ElectivaEmbarazada = "QX-SOL-T-2107";
    public const string ElectivaMayor = "QX-SOL-T-2108";
    public const string Electiva = "QX-SOL-T-2109";

    /// <summary>QX-21.2 a QX-21.4: la emergencia entra en SALA-T21A, que ya tiene dos cirugías a esa hora y una más tarde.</summary>
    public const string SalaRetraso = "SALA-T21A";
    public const string EmergenciaRetraso = "QX-SOL-T-2111";
    public const string SolicitudPrimera = "QX-SOL-T-2112";
    public const string SolicitudSegunda = "QX-SOL-T-2113";
    public const string SolicitudTarde = "QX-SOL-T-2114";
    public const string Primera = "QX-T-2112";
    public const string Segunda = "QX-T-2113";
    public const string Tarde = "QX-T-2114";

    /// <summary>QX-21.3: alguien del equipo de la primera tiene otra cirugía en SALA-T21C de 10:00 a 11:00.</summary>
    public const string PersonalCompartido = "0193a5b0-0000-7000-8000-00000000e121";

    /// <summary>QX-21.5: en SALA-T21B hay una cirugía en curso a la hora de la emergencia.</summary>
    public const string SalaEnCurso = "SALA-T21B";
    public const string EmergenciaEnCurso = "QX-SOL-T-2121";
    public const string EnCurso = "QX-T-2122";

    /// <summary>En SALA-T21D hay emergencias programadas: una igual no las mueve; una embarazada sí.</summary>
    public const string SalaEmergencias = "SALA-T21D";
    public const string EmergenciaIgual = "QX-SOL-T-2131";
    public const string EmergenciaConEmbarazo = "QX-SOL-T-2132";
    public const string EmergenciaLibre = "QX-SOL-T-2133";
    public const string EmergenciaProgramada = "QX-T-2134";
    public const string EmergenciaQueCede = "QX-T-2135";

    /// <summary>Rollback: SALA-T21E tiene una electiva a la hora de la emergencia.</summary>
    public const string SalaRollback = "SALA-T21E";
    public const string EmergenciaRollback = "QX-SOL-T-2141";
    public const string SolicitudRollback = "QX-SOL-T-2142";
    public const string CirugiaRollback = "QX-T-2142";

    public const string Sql = $"""
        INSERT INTO salas (clave_sala, nombre, tipo, estado) VALUES
            ('{SalaRetraso}', 'Sala de prueba de retraso', 'GENERAL', 'DISPONIBLE'),
            ('{SalaEnCurso}', 'Sala de prueba en curso', 'GENERAL', 'DISPONIBLE'),
            ('SALA-T21C', 'Sala de prueba del equipo', 'GENERAL', 'DISPONIBLE'),
            ('{SalaEmergencias}', 'Sala de prueba de emergencias', 'GENERAL', 'DISPONIBLE'),
            ('{SalaRollback}', 'Sala de prueba de rollback', 'GENERAL', 'DISPONIBLE');
        INSERT INTO solicitudes_cirugia (folio, modulo_origen, folio_referencia, paciente_uuid, procedimiento_id,
            diagnostico, cie10, tipo_cirugia, edad_paciente, paciente_embarazada, requiere_sangre, estado, fecha_solicitud)
        SELECT v.folio, 'CE', 'REF-' || right(v.folio, 4), ('0193a5b0-0000-7000-8000-00000000d' || right(v.folio, 3))::uuid, p.id,
               'Diagnóstico de prueba', 'K35.8', v.tipo, v.edad, v.embarazada, false, v.estado, v.fecha::timestamp
        FROM (VALUES
            ('{EmergenciaEmbarazada}', 'PRC-004', 'EMERGENCIA', 29, true, 'SOLICITADA', '2026-12-09T08:09:00'),
            ('{Emergencia}', 'PRC-001', 'EMERGENCIA', 30, false, 'SOLICITADA', '2026-12-09T08:08:00'),
            ('{UrgenteEmbarazada}', 'PRC-005', 'URGENTE', 25, true, 'SOLICITADA', '2026-12-09T08:07:00'),
            ('{UrgenteMenor}', 'PRC-001', 'URGENTE', 10, NULL, 'SOLICITADA', '2026-12-09T08:05:00'),
            ('{UrgenteMayor}', 'PRC-003', 'URGENTE', 70, false, 'SOLICITADA', '2026-12-09T08:06:00'),
            ('{UrgenteSinDato}', 'PRC-001', 'URGENTE', NULL, NULL, 'SOLICITADA', '2026-12-09T08:01:00'),
            ('{ElectivaEmbarazada}', 'PRC-002', 'ELECTIVA', 31, true, 'SOLICITADA', '2026-12-09T08:04:00'),
            ('{ElectivaMayor}', 'PRC-002', 'ELECTIVA', 65, false, 'SOLICITADA', '2026-12-09T08:03:00'),
            ('{Electiva}', 'PRC-002', 'ELECTIVA', 40, false, 'SOLICITADA', '2026-12-09T08:02:00'),
            ('{EmergenciaRetraso}', 'PRC-001', 'EMERGENCIA', 35, false, 'SOLICITADA', '2026-12-09T09:00:00'),
            ('{SolicitudPrimera}', 'PRC-001', 'ELECTIVA', 50, false, 'PROGRAMADA', '2026-12-09T09:00:00'),
            ('{SolicitudSegunda}', 'PRC-002', 'URGENTE', 40, false, 'PROGRAMADA', '2026-12-09T09:00:00'),
            ('{SolicitudTarde}', 'PRC-001', 'ELECTIVA', 45, false, 'PROGRAMADA', '2026-12-09T09:00:00'),
            ('QX-SOL-T-2115', 'PRC-001', 'ELECTIVA', 45, false, 'PROGRAMADA', '2026-12-09T09:00:00'),
            ('{EmergenciaEnCurso}', 'PRC-001', 'EMERGENCIA', NULL, NULL, 'SOLICITADA', '2026-12-09T09:00:00'),
            ('QX-SOL-T-2122', 'PRC-002', 'ELECTIVA', 40, false, 'PROGRAMADA', '2026-12-09T09:00:00'),
            ('{EmergenciaIgual}', 'PRC-001', 'EMERGENCIA', 40, false, 'SOLICITADA', '2026-12-09T09:00:00'),
            ('{EmergenciaConEmbarazo}', 'PRC-004', 'EMERGENCIA', 27, true, 'SOLICITADA', '2026-12-09T09:00:00'),
            ('{EmergenciaLibre}', 'PRC-001', 'EMERGENCIA', 40, false, 'SOLICITADA', '2026-12-09T09:00:00'),
            ('QX-SOL-T-2134', 'PRC-001', 'EMERGENCIA', 60, false, 'PROGRAMADA', '2026-12-09T09:00:00'),
            ('QX-SOL-T-2135', 'PRC-001', 'EMERGENCIA', 60, false, 'PROGRAMADA', '2026-12-09T09:00:00'),
            ('{EmergenciaRollback}', 'PRC-001', 'EMERGENCIA', 40, false, 'SOLICITADA', '2026-12-09T09:00:00'),
            ('{SolicitudRollback}', 'PRC-001', 'ELECTIVA', 40, false, 'PROGRAMADA', '2026-12-09T09:00:00')
        ) AS v (folio, procedimiento, tipo, edad, embarazada, estado, fecha)
        JOIN procedimientos p ON p.clave_procedimiento = v.procedimiento;
        INSERT INTO cirugias (folio, sala_id, estado, solicitud_id, inicio_programado, fin_programado)
        SELECT v.folio, sa.id, v.estado, so.id, v.inicio::timestamp, v.fin::timestamp
        FROM (VALUES
            ('{Primera}', '{SalaRetraso}', 'PROGRAMADA', '{SolicitudPrimera}', '2027-03-01T09:00:00', '2027-03-01T10:00:00'),
            ('{Segunda}', '{SalaRetraso}', 'PROGRAMADA', '{SolicitudSegunda}', '2027-03-01T10:00:00', '2027-03-01T11:30:00'),
            ('{Tarde}', '{SalaRetraso}', 'PROGRAMADA', '{SolicitudTarde}', '2027-03-01T15:00:00', '2027-03-01T16:00:00'),
            ('QX-T-2115', 'SALA-T21C', 'PROGRAMADA', 'QX-SOL-T-2115', '2027-03-01T10:00:00', '2027-03-01T11:00:00'),
            ('{EnCurso}', '{SalaEnCurso}', 'EN_CURSO', 'QX-SOL-T-2122', '2027-03-02T08:30:00', '2027-03-02T10:00:00'),
            ('{EmergenciaProgramada}', '{SalaEmergencias}', 'PROGRAMADA', 'QX-SOL-T-2134', '2027-03-03T09:00:00', '2027-03-03T10:00:00'),
            ('{EmergenciaQueCede}', '{SalaEmergencias}', 'PROGRAMADA', 'QX-SOL-T-2135', '2027-03-03T12:00:00', '2027-03-03T13:00:00'),
            ('{CirugiaRollback}', '{SalaRollback}', 'PROGRAMADA', '{SolicitudRollback}', '2027-03-04T09:00:00', '2027-03-04T10:00:00')
        ) AS v (folio, sala, estado, solicitud, inicio, fin)
        JOIN salas sa ON sa.clave_sala = v.sala
        JOIN solicitudes_cirugia so ON so.folio = v.solicitud;
        INSERT INTO equipo_quirurgico (cirugia_id, personal_uuid, rol, nombre_completo)
        SELECT c.id, '{PersonalCompartido}', v.rol, 'Persona de prueba compartida'
        FROM (VALUES ('{Primera}', 'CIRUJANO'), ('QX-T-2115', 'AYUDANTE')) AS v (folio, rol)
        JOIN cirugias c ON c.folio = v.folio;
        """;
}
