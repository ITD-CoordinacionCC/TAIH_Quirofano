namespace Quirofano.Api.Test.BaseDatos;

/// <summary>
/// Cirugías y personal de prueba del equipo quirúrgico (QX-05). Cada escenario usa su propia
/// cirugía y sus propias personas, para que el orden de las pruebas no importe.
/// </summary>
public static class EquipoPrueba
{
    public const string SalaA = "SALA-T05";
    public const string SalaB = "SALA-T06";

    /// <summary>Programada, sin equipo: se asigna el equipo completo (QX-05.1).</summary>
    public const string Completa = "QX-T-0501";

    /// <summary>Programada, sin equipo: rechazos que no deben guardar nada.</summary>
    public const string SinCambios = "QX-T-0502";

    /// <summary>Programada el 2026-12-22 de 09:00 a 11:00 en SALA-T05, con Ocupada como cirujana.</summary>
    public const string ConOcupada = "QX-T-0503";

    /// <summary>Programada el 2026-12-22 de 10:00 a 12:00 en SALA-T06: se empalma con ConOcupada.</summary>
    public const string Empalmada = "QX-T-0504";

    /// <summary>Programada el 2026-12-22 de 11:00 a 12:00 en SALA-T05: empieza cuando termina ConOcupada.</summary>
    public const string Contigua = "QX-T-0505";

    /// <summary>Cancelada el 2026-12-22 de 10:00 a 11:00, con EnCancelada: no la ocupa.</summary>
    public const string Cancelada = "QX-T-0506";

    /// <summary>Programada, con Repetida como ayudante (QX-05.5).</summary>
    public const string ConRepetida = "QX-T-0507";

    public const string Terminada = "QX-T-0508";

    /// <summary>Programada, sin equipo: la asignación falla a mitad del guardado (rollback).</summary>
    public const string Rollback = "QX-T-0509";

    public const string Ocupada = "0193a5b0-0000-7000-8000-0000000005a1";
    public const string EnCancelada = "0193a5b0-0000-7000-8000-0000000005a2";
    public const string Repetida = "0193a5b0-0000-7000-8000-0000000005a3";
    public const string Nueva = "0193a5b0-0000-7000-8000-0000000005a4";

    public const string Sql = $"""
        INSERT INTO salas (clave_sala, nombre, tipo, estado) VALUES
            ('{SalaA}', 'Sala de prueba del equipo A', 'GENERAL', 'DISPONIBLE'),
            ('{SalaB}', 'Sala de prueba del equipo B', 'GENERAL', 'DISPONIBLE');
        INSERT INTO solicitudes_cirugia (folio, modulo_origen, folio_referencia, paciente_uuid, procedimiento_id,
            diagnostico, cie10, tipo_cirugia, requiere_sangre, estado, fecha_solicitud)
        SELECT 'QX-SOL-' || v.folio, 'CE', 'REF-' || v.folio, gen_random_uuid(), p.id, 'Diagnóstico de prueba', 'K80.1',
               'ELECTIVA', false, 'PROGRAMADA', '2026-12-08T10:00:00'
        FROM (VALUES ('{Completa}'), ('{SinCambios}'), ('{ConOcupada}'), ('{Empalmada}'), ('{Contigua}'), ('{Cancelada}'),
            ('{ConRepetida}'), ('{Terminada}'), ('{Rollback}')) AS v (folio)
        JOIN procedimientos p ON p.clave_procedimiento = 'PRC-001';
        INSERT INTO cirugias (folio, sala_id, estado, solicitud_id, inicio_programado, fin_programado, motivo_cancelacion)
        SELECT v.folio, sa.id, v.estado, so.id, v.inicio::timestamp, v.fin::timestamp,
               CASE WHEN v.estado = 'CANCELADA' THEN 'DECISION_MEDICA' END
        FROM (VALUES
            ('{Completa}', '{SalaA}', 'PROGRAMADA', '2026-12-21T09:00:00', '2026-12-21T10:00:00'),
            ('{SinCambios}', '{SalaA}', 'PROGRAMADA', '2026-12-21T10:00:00', '2026-12-21T11:00:00'),
            ('{ConOcupada}', '{SalaA}', 'PROGRAMADA', '2026-12-22T09:00:00', '2026-12-22T11:00:00'),
            ('{Empalmada}', '{SalaB}', 'PROGRAMADA', '2026-12-22T10:00:00', '2026-12-22T12:00:00'),
            ('{Contigua}', '{SalaA}', 'PROGRAMADA', '2026-12-22T11:00:00', '2026-12-22T12:00:00'),
            ('{Cancelada}', '{SalaA}', 'CANCELADA', '2026-12-22T10:00:00', '2026-12-22T11:00:00'),
            ('{ConRepetida}', '{SalaA}', 'PROGRAMADA', '2026-12-23T09:00:00', '2026-12-23T10:00:00'),
            ('{Terminada}', '{SalaA}', 'TERMINADA', '2026-12-09T09:00:00', '2026-12-09T10:00:00'),
            ('{Rollback}', '{SalaA}', 'PROGRAMADA', '2026-12-23T10:00:00', '2026-12-23T11:00:00')
        ) AS v (folio, sala, estado, inicio, fin)
        JOIN salas sa ON sa.clave_sala = v.sala
        JOIN solicitudes_cirugia so ON so.folio = 'QX-SOL-' || v.folio;
        INSERT INTO equipo_quirurgico (cirugia_id, personal_uuid, rol, nombre_completo)
        SELECT c.id, v.persona::uuid, v.rol, 'Persona de prueba'
        FROM (VALUES ('{ConOcupada}', '{Ocupada}', 'CIRUJANO'), ('{Cancelada}', '{EnCancelada}', 'CIRUJANO'),
            ('{ConRepetida}', '{Repetida}', 'AYUDANTE')) AS v (folio, persona, rol)
        JOIN cirugias c ON c.folio = v.folio;
        """;
}
