namespace Quirofano.Api.Test.BaseDatos;

/// <summary>
/// Cirugías de prueba del pedido de medicamentos a Farmacia (QX-22), cada escenario con la suya, en
/// la sala SALA-MED. Todas tienen de equipo a un anestesiólogo y a un cirujano. El paciente de la
/// QX-T-22NN es 0193a5b0-0000-7000-8000-00000000f2NN.
/// </summary>
public static class MedicamentosPrueba
{
    public const string Sala = "SALA-MED";

    /// <summary>En curso; su verificación confirmó las alergias con el resumen de Expediente.</summary>
    public const string ConAlergiasValidadas = "QX-T-2201";

    /// <summary>Programada, sin verificación.</summary>
    public const string SinVerificacion = "QX-T-2202";

    /// <summary>En preparación; la última verificación dejó las alergias sin revisar.</summary>
    public const string AlergiasSinRevisar = "QX-T-2203";

    /// <summary>En curso: los rechazos no la cambian.</summary>
    public const string SinCambios = "QX-T-2204";

    public const string Terminada = "QX-T-2205";
    public const string Cancelada = "QX-T-2206";

    /// <summary>En curso: el guardado falla a mitad (rollback).</summary>
    public const string Rollback = "QX-T-2207";

    /// <summary>En curso: Farmacia no recibe sus pedidos.</summary>
    public const string FarmaciaNoRecibe = "QX-T-2208";

    /// <summary>En curso; Expediente no mandó el resumen clínico, aunque se marcó el punto de alergias.</summary>
    public const string SinResumenClinico = "QX-T-2209";

    /// <summary>En curso: Farmacia ya tenía el pedido y responde 200.</summary>
    public const string PedidoRepetido = "QX-T-2210";

    public const string AnestesiologoUuid = "0193a5b0-0000-7000-8000-000000002201";
    public const string CirujanoUuid = "0193a5b0-0000-7000-8000-000000002202";

    public static string Paciente(string folio) => "0193a5b0-0000-7000-8000-00000000f2" + folio[^2..];

    public const string Sql = $"""
        INSERT INTO salas (clave_sala, nombre, tipo, estado) VALUES ('{Sala}', 'Sala de prueba de los medicamentos', 'GENERAL', 'DISPONIBLE');
        INSERT INTO solicitudes_cirugia (folio, modulo_origen, folio_referencia, paciente_uuid, procedimiento_id,
            diagnostico, cie10, tipo_cirugia, requiere_sangre, estado, fecha_solicitud)
        SELECT 'QX-SOL-' || v.folio, 'CE', 'REF-' || v.folio, ('0193a5b0-0000-7000-8000-00000000f2' || right(v.folio, 2))::uuid, p.id,
               'Diagnóstico de prueba', 'K35.8', 'ELECTIVA', false, 'PROGRAMADA', '2026-12-08T10:00:00'
        FROM (VALUES ('{ConAlergiasValidadas}'), ('{SinVerificacion}'), ('{AlergiasSinRevisar}'), ('{SinCambios}'), ('{Terminada}'),
                     ('{Cancelada}'), ('{Rollback}'), ('{FarmaciaNoRecibe}'), ('{SinResumenClinico}'), ('{PedidoRepetido}')) AS v (folio)
        JOIN procedimientos p ON p.clave_procedimiento = 'PRC-001';
        INSERT INTO cirugias (folio, sala_id, estado, solicitud_id, inicio_programado, fin_programado, motivo_cancelacion)
        SELECT v.folio, sa.id, v.estado, so.id,
               '2027-04-01T00:00:00'::timestamp + make_interval(hours => v.hora),
               '2027-04-01T00:00:00'::timestamp + make_interval(hours => v.hora + 1),
               CASE WHEN v.estado = 'CANCELADA' THEN 'PACIENTE_NO_APTO' END
        FROM (VALUES ('{ConAlergiasValidadas}', 'EN_CURSO', 0), ('{SinVerificacion}', 'PROGRAMADA', 1),
                     ('{AlergiasSinRevisar}', 'EN_PREPARACION', 2), ('{SinCambios}', 'EN_CURSO', 3), ('{Terminada}', 'TERMINADA', 4),
                     ('{Cancelada}', 'CANCELADA', 5), ('{Rollback}', 'EN_CURSO', 6), ('{FarmaciaNoRecibe}', 'EN_CURSO', 7),
                     ('{SinResumenClinico}', 'EN_CURSO', 8), ('{PedidoRepetido}', 'EN_CURSO', 9)) AS v (folio, estado, hora)
        JOIN salas sa ON sa.clave_sala = '{Sala}'
        JOIN solicitudes_cirugia so ON so.folio = 'QX-SOL-' || v.folio;
        INSERT INTO equipo_quirurgico (cirugia_id, personal_uuid, rol, nombre_completo)
        SELECT c.id, e.persona::uuid, e.rol, e.nombre
        FROM cirugias c
        CROSS JOIN (VALUES ('{AnestesiologoUuid}', 'ANESTESIOLOGO', 'Anestesiólogo de los medicamentos'),
                           ('{CirujanoUuid}', 'CIRUJANO', 'Cirujano de los medicamentos')) AS e (persona, rol, nombre)
        WHERE c.folio LIKE 'QX-T-22%';
        INSERT INTO verificaciones_preoperatorias (cirugia_id, resultado, motivo, identidad, resumen_clinico, sangre, responsable, registrada_en)
        SELECT c.id, v.resultado, v.motivo, 'CONFIRMADO', v.resumen, 'NO_REQUERIDO', 'prueba', v.fecha::timestamp
        FROM (VALUES
            ('{ConAlergiasValidadas}', 'APTA', NULL, 'CONFIRMADO', '2026-12-09T08:00:00'),
            ('{AlergiasSinRevisar}', 'APTA', NULL, 'CONFIRMADO', '2026-12-09T08:00:00'),
            ('{AlergiasSinRevisar}', 'NO_APTA', 'Alergias sin revisar', 'CONFIRMADO', '2026-12-09T09:00:00'),
            ('{SinResumenClinico}', 'NO_APTA', 'Sin resumen clínico', 'NO_ENCONTRADO', '2026-12-09T08:00:00')
        ) AS v (folio, resultado, motivo, resumen, fecha)
        JOIN cirugias c ON c.folio = v.folio
        ORDER BY v.fecha;
        INSERT INTO puntos_verificacion (verificacion_id, punto, cumplido)
        SELECT ve.id, 'ALERGIAS_REVISADAS', ve.motivo IS DISTINCT FROM 'Alergias sin revisar'
        FROM verificaciones_preoperatorias ve
        JOIN cirugias c ON c.id = ve.cirugia_id
        WHERE c.folio LIKE 'QX-T-22%';
        """;
}
