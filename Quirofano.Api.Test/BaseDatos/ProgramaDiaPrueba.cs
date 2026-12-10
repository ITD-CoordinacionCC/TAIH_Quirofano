namespace Quirofano.Api.Test.BaseDatos;

/// <summary>
/// Cirugías de prueba del programa del día (QX-19). El 2026-12-31 solo lo usan estas, en SALA-T19
/// y SALA-T20; una del día anterior y otra del siguiente no deben aparecer.
/// </summary>
public static class ProgramaDiaPrueba
{
    public const string Fecha = "2026-12-31";
    public const string SalaA = "SALA-T19";
    public const string SalaB = "SALA-T20";

    /// <summary>08:00 en SALA-T19, programada.</summary>
    public const string Primera = "QX-T-1901";

    /// <summary>08:00 en SALA-T20, suspendida.</summary>
    public const string Suspendida = "QX-T-1902";

    /// <summary>10:00 en SALA-T19, cancelada.</summary>
    public const string Cancelada = "QX-T-1903";

    /// <summary>12:00 en SALA-T20, programada.</summary>
    public const string Ultima = "QX-T-1904";

    public const string DiaSiguiente = "QX-T-1905";
    public const string DiaAnterior = "QX-T-1906";

    public const string Sql = $"""
        INSERT INTO salas (clave_sala, nombre, tipo, estado) VALUES
            ('{SalaA}', 'Sala A del programa', 'GENERAL', 'DISPONIBLE'),
            ('{SalaB}', 'Sala B del programa', 'GENERAL', 'DISPONIBLE');
        INSERT INTO solicitudes_cirugia (folio, modulo_origen, folio_referencia, paciente_uuid, procedimiento_id,
            diagnostico, cie10, tipo_cirugia, requiere_sangre, estado, fecha_solicitud)
        SELECT 'QX-SOL-' || v.folio, 'CE', 'REF-' || v.folio, ('0193a5b0-0000-7000-8000-00000000' || right(v.folio, 4))::uuid, p.id,
               'Apendicitis aguda', 'K35.8', v.tipo, false, 'PROGRAMADA', '2026-12-08T10:00:00'
        FROM (VALUES ('{Primera}', 'ELECTIVA'), ('{Suspendida}', 'ELECTIVA'), ('{Cancelada}', 'ELECTIVA'), ('{Ultima}', 'URGENTE'),
                     ('{DiaSiguiente}', 'ELECTIVA'), ('{DiaAnterior}', 'ELECTIVA')) AS v (folio, tipo)
        JOIN procedimientos p ON p.clave_procedimiento = 'PRC-001';
        INSERT INTO cirugias (folio, sala_id, estado, solicitud_id, inicio_programado, fin_programado, motivo_cancelacion)
        SELECT v.folio, sa.id, v.estado, so.id, v.inicio::timestamp, v.inicio::timestamp + interval '1 hour',
               CASE WHEN v.estado = 'CANCELADA' THEN 'DECISION_MEDICA' END
        FROM (VALUES ('{Primera}', '{SalaA}', 'PROGRAMADA', '2026-12-31T08:00:00'),
                     ('{Suspendida}', '{SalaB}', 'SUSPENDIDA', '2026-12-31T08:00:00'),
                     ('{Cancelada}', '{SalaA}', 'CANCELADA', '2026-12-31T10:00:00'),
                     ('{Ultima}', '{SalaB}', 'PROGRAMADA', '2026-12-31T12:00:00'),
                     ('{DiaSiguiente}', '{SalaA}', 'PROGRAMADA', '2027-01-01T00:00:00'),
                     ('{DiaAnterior}', '{SalaA}', 'PROGRAMADA', '2026-12-30T22:00:00')) AS v (folio, sala, estado, inicio)
        JOIN salas sa ON sa.clave_sala = v.sala
        JOIN solicitudes_cirugia so ON so.folio = 'QX-SOL-' || v.folio;
        """;
}
