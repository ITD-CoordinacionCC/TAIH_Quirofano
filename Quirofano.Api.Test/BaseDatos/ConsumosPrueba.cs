namespace Quirofano.Api.Test.BaseDatos;

/// <summary>
/// Cirugías de prueba de los consumos (QX-10), cada escenario con la suya, en la sala SALA-T18.
/// Todas tienen de equipo a una circulante y a un cirujano.
/// </summary>
public static class ConsumosPrueba
{
    public const string Sala = "SALA-T18";

    /// <summary>En curso: se le registra material.</summary>
    public const string Material = "QX-T-1001";

    /// <summary>En curso: se le registra un medicamento.</summary>
    public const string Medicamento = "QX-T-1002";

    /// <summary>Terminada: se le registra una unidad de sangre.</summary>
    public const string Sangre = "QX-T-1003";

    /// <summary>En curso: los rechazos no la cambian.</summary>
    public const string SinCambios = "QX-T-1004";

    public const string EnPreparacion = "QX-T-1005";

    /// <summary>En curso, con una unidad de sangre ya registrada.</summary>
    public const string ConUnidad = "QX-T-1006";

    public const string CirculanteUuid = "0193a5b0-0000-7000-8000-000000001001";
    public const string CirujanoUuid = "0193a5b0-0000-7000-8000-000000001002";

    /// <summary>La unidad de sangre que ya registró ConUnidad.</summary>
    public const string UnidadRegistrada = "0193a5b0-0000-7000-8000-00000000100a";

    public const string Sql = $"""
        INSERT INTO salas (clave_sala, nombre, tipo, estado) VALUES ('{Sala}', 'Sala de prueba de consumos', 'GENERAL', 'DISPONIBLE');
        INSERT INTO solicitudes_cirugia (folio, modulo_origen, folio_referencia, paciente_uuid, procedimiento_id,
            diagnostico, cie10, tipo_cirugia, requiere_sangre, estado, fecha_solicitud)
        SELECT 'QX-SOL-' || v.folio, 'CE', 'REF-' || v.folio, gen_random_uuid(), p.id, 'Apendicitis aguda', 'K35.8',
               'ELECTIVA', false, 'PROGRAMADA', '2026-12-08T10:00:00'
        FROM (VALUES ('{Material}'), ('{Medicamento}'), ('{Sangre}'), ('{SinCambios}'), ('{EnPreparacion}'), ('{ConUnidad}')) AS v (folio)
        JOIN procedimientos p ON p.clave_procedimiento = 'PRC-001';
        INSERT INTO cirugias (folio, sala_id, estado, solicitud_id, inicio_programado, fin_programado)
        SELECT v.folio, sa.id, v.estado, so.id,
               '2026-12-09T00:00:00'::timestamp + make_interval(hours => v.hora),
               '2026-12-09T00:00:00'::timestamp + make_interval(hours => v.hora + 1)
        FROM (VALUES ('{Material}', 'EN_CURSO', 0), ('{Medicamento}', 'EN_CURSO', 1), ('{Sangre}', 'TERMINADA', 2),
                     ('{SinCambios}', 'EN_CURSO', 3), ('{EnPreparacion}', 'EN_PREPARACION', 4), ('{ConUnidad}', 'EN_CURSO', 5))
            AS v (folio, estado, hora)
        JOIN salas sa ON sa.clave_sala = '{Sala}'
        JOIN solicitudes_cirugia so ON so.folio = 'QX-SOL-' || v.folio;
        INSERT INTO equipo_quirurgico (cirugia_id, personal_uuid, rol, nombre_completo)
        SELECT c.id, e.persona::uuid, e.rol, e.nombre
        FROM cirugias c
        CROSS JOIN (VALUES ('{CirculanteUuid}', 'CIRCULANTE', 'Circulante de consumos'),
                           ('{CirujanoUuid}', 'CIRUJANO', 'Cirujano de consumos')) AS e (persona, rol, nombre)
        WHERE c.folio LIKE 'QX-T-10%';
        INSERT INTO consumos_cirugia (cirugia_id, tipo, cantidad, folio_entrega, unidad_uid, circulante_uuid, responsable, registrado_en)
        SELECT c.id, 'SANGRE', 1, 'ENT-T-0001', '{UnidadRegistrada}', '{CirculanteUuid}', 'prueba-consumos', '2026-12-10T01:00:00'
        FROM cirugias c
        WHERE c.folio = '{ConUnidad}';
        """;
}
