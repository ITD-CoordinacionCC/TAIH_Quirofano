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

    /// <summary>Otro día, para la ficha: en preparación, en curso y terminada.</summary>
    public const string EnPreparacion = "QX-T-1907";
    public const string EnCurso = "QX-T-1908";
    public const string Terminada = "QX-T-1909";
    public const string SuspendidaNoApta = "QX-T-1910";

    /// <summary>Va en todos los textos clínicos de estas cirugías: la ficha nunca lo devuelve.</summary>
    public const string Clinico = "CONTENIDO-CLINICO";

    /// <summary>Como lo guarda la verificación no apta: con los puntos que fallaron.</summary>
    private const string MotivoNoApta =
        "Verificación preoperatoria no apta. Puntos no cumplidos: ALERGIAS_REVISADAS, AYUNO_CUMPLIDO.";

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
        INSERT INTO movimientos_cirugia (cirugia_id, tipo, motivo, fecha)
        SELECT id, 'SUSPENSION', 'FALTA_DE_PERSONAL', '2026-12-09T09:00:00' FROM cirugias WHERE folio = '{Suspendida}';

        INSERT INTO solicitudes_cirugia (folio, modulo_origen, folio_referencia, paciente_uuid, procedimiento_id,
            diagnostico, cie10, tipo_cirugia, requiere_sangre, estado, fecha_solicitud)
        SELECT 'QX-SOL-' || v.folio, 'URG', 'REF-' || v.folio, ('0193a5b0-0000-7000-8000-00000000' || right(v.folio, 4))::uuid, p.id,
               '{Clinico}', 'K35.8', 'URGENTE', false, 'PROGRAMADA', '2027-02-10T10:00:00'
        FROM (VALUES ('{EnPreparacion}'), ('{EnCurso}'), ('{Terminada}')) AS v (folio)
        JOIN procedimientos p ON p.clave_procedimiento = 'PRC-001';
        INSERT INTO cirugias (folio, sala_id, estado, solicitud_id, inicio_programado, fin_programado,
            encargado_verificacion, folio_banco_sangre, folio_reserva_cama)
        SELECT v.folio, sa.id, v.estado, so.id, v.inicio::timestamp, v.inicio::timestamp + interval '1 hour',
               'enfermera-ficha', 'BS-' || v.folio, 'PH-RES-' || v.folio
        FROM (VALUES ('{EnPreparacion}', 'EN_PREPARACION', '2027-02-15T08:00:00'),
                     ('{EnCurso}', 'EN_CURSO', '2027-02-15T10:00:00'),
                     ('{Terminada}', 'TERMINADA', '2027-02-15T12:00:00')) AS v (folio, estado, inicio)
        JOIN salas sa ON sa.clave_sala = '{SalaA}'
        JOIN solicitudes_cirugia so ON so.folio = 'QX-SOL-' || v.folio;
        INSERT INTO equipo_quirurgico (cirugia_id, personal_uuid, rol, nombre_completo)
        SELECT c.id, v.persona::uuid, v.rol, 'Persona de la ficha'
        FROM cirugias c
        CROSS JOIN (VALUES ('0193a5b0-0000-7000-8000-000000001911', 'CIRUJANO'),
                           ('0193a5b0-0000-7000-8000-000000001912', 'ANESTESIOLOGO'),
                           ('0193a5b0-0000-7000-8000-000000001913', 'CIRCULANTE')) AS v (persona, rol)
        WHERE c.folio IN ('{EnPreparacion}', '{EnCurso}', '{Terminada}');
        INSERT INTO verificaciones_preoperatorias (cirugia_id, resultado, identidad, resumen_clinico, sangre, responsable, registrada_en)
        SELECT id, 'APTA', 'CONFIRMADO', 'CONFIRMADO', 'NO_REQUERIDO', 'enfermera-ficha', '2027-02-15T07:00:00'
        FROM cirugias WHERE folio IN ('{EnPreparacion}', '{EnCurso}', '{Terminada}');
        INSERT INTO fases_cirugia_segura (cirugia_id, fase, responsable, registrada_en)
        SELECT c.id, v.fase, 'enfermera-ficha', '2027-02-15T07:30:00'
        FROM (VALUES ('{EnPreparacion}', 'ENTRADA'),
                     ('{EnCurso}', 'ENTRADA'), ('{EnCurso}', 'PAUSA_QUIRURGICA'),
                     ('{Terminada}', 'ENTRADA'), ('{Terminada}', 'PAUSA_QUIRURGICA'), ('{Terminada}', 'SALIDA')) AS v (folio, fase)
        JOIN cirugias c ON c.folio = v.folio;
        INSERT INTO conteos_quirurgicos (cirugia_id, gasas_entregadas, gasas_contadas, instrumental_entregado,
            instrumental_contado, instrumental_no_utilizado, responsable, registrado_en)
        SELECT id, 10, 10, 5, 5, 0, 'enfermera-ficha', '2027-02-15T12:40:00' FROM cirugias WHERE folio = '{Terminada}';
        INSERT INTO anestesias (cirugia_id, tipo_anestesia, clasificacion_asa, hora_inicio, anestesiologo_uuid,
            folio_documento, responsable, registrada_en)
        SELECT id, 'GENERAL', 2, '2027-02-15T10:05:00', '0193a5b0-0000-7000-8000-000000001912', 'EC-ANE-' || right(folio, 4), 'anestesia-ficha',
               '2027-02-15T10:10:00'
        FROM cirugias WHERE folio IN ('{EnCurso}', '{Terminada}');
        INSERT INTO despachos_farmacia (cirugia_id, folio_referencia, folio_despacho, estado_farmacia, anestesiologo_uuid,
            alergias_validadas, responsable, solicitado_en)
        SELECT id, 'QX-MED-FICHA', 'FAR-DES-1908', 'PENDIENTE', '0193a5b0-0000-7000-8000-000000001912', true, 'anestesia-ficha',
               '2027-02-15T10:15:00'
        FROM cirugias WHERE folio = '{EnCurso}';
        INSERT INTO estudios_imagen (cirugia_id, estudio, indicaciones, cirujano_uuid, folio_imagenologia, responsable, solicitado_en)
        SELECT id, 'FLUOROSCOPIA', '{Clinico}', '0193a5b0-0000-7000-8000-000000001911', 'IMG-1908', 'cirujano-ficha',
               '2027-02-15T10:20:00'
        FROM cirugias WHERE folio = '{EnCurso}';
        INSERT INTO pedidos_sangre_adicionales (cirugia_id, componente, unidades, folio_banco_sangre, responsable, solicitado_en)
        SELECT id, 'ERITROCITOS', 1, 'BS-URGENTE-1908', 'anestesia-ficha', '2027-02-15T10:25:00'
        FROM cirugias WHERE folio = '{EnCurso}';
        INSERT INTO solicitudes_sangre_estabilizacion (solicitud_id, folio_banco_sangre, componente, solicitadas, entregadas, pendientes)
        SELECT id, 'BS-ESTABLE-1908', 'ERITROCITOS', 2, 2, 0 FROM solicitudes_cirugia WHERE folio = 'QX-SOL-{EnCurso}';
        INSERT INTO incidencias_cirugia (cirugia_id, numero, tipo, descripcion, ocurrio_en, autor_uuid, folio_documento,
            responsable, registrada_en)
        SELECT id, 1, 'OTRA', '{Clinico}', '2027-02-15T10:30:00', '0193a5b0-0000-7000-8000-000000001911', 'EC-INC-1908',
               'cirujano-ficha', '2027-02-15T10:35:00'
        FROM cirugias WHERE folio = '{EnCurso}';
        INSERT INTO notas_postoperatorias (cirugia_id, procedimiento_realizado, hallazgos, sangrado_ml, complicaciones,
            cirujano_uuid, folio_documento, responsable, registrada_en)
        SELECT id, '{Clinico}', '{Clinico}', 100, '{Clinico}', '0193a5b0-0000-7000-8000-000000001911', 'EC-NOTA-1909',
               'cirujano-ficha', '2027-02-15T13:00:00'
        FROM cirugias WHERE folio = '{Terminada}';
        INSERT INTO entregas_recuperacion (cirugia_id, folio_ingreso, tipo_anestesia, indicaciones, entregado_por_uuid,
            hora_salida_sala, responsable)
        SELECT id, 'PH-ING-1909', 'GENERAL', '{Clinico}', '0193a5b0-0000-7000-8000-000000001913', '2027-02-15T13:10:00', 'enfermera-ficha'
        FROM cirugias WHERE folio = '{Terminada}';

        INSERT INTO solicitudes_cirugia (folio, modulo_origen, folio_referencia, paciente_uuid, procedimiento_id,
            diagnostico, cie10, tipo_cirugia, requiere_sangre, estado, fecha_solicitud)
        SELECT 'QX-SOL-{SuspendidaNoApta}', 'URG', 'REF-{SuspendidaNoApta}', '0193a5b0-0000-7000-8000-000000001910', p.id,
               '{Clinico}', 'K35.8', 'URGENTE', false, 'PROGRAMADA', '2027-02-10T10:00:00'
        FROM procedimientos p WHERE p.clave_procedimiento = 'PRC-001';
        INSERT INTO cirugias (folio, sala_id, estado, solicitud_id, inicio_programado, fin_programado)
        SELECT '{SuspendidaNoApta}', sa.id, 'SUSPENDIDA', so.id, '2027-02-15T14:00:00', '2027-02-15T15:00:00'
        FROM salas sa, solicitudes_cirugia so
        WHERE sa.clave_sala = '{SalaA}' AND so.folio = 'QX-SOL-{SuspendidaNoApta}';
        INSERT INTO verificaciones_preoperatorias (cirugia_id, resultado, identidad, resumen_clinico, sangre, motivo,
            responsable, registrada_en)
        SELECT id, 'NO_APTA', 'CONFIRMADO', 'CONFIRMADO', 'NO_REQUERIDO', '{MotivoNoApta}', 'enfermera-ficha',
               '2027-02-15T13:30:00'
        FROM cirugias WHERE folio = '{SuspendidaNoApta}';
        INSERT INTO movimientos_cirugia (cirugia_id, tipo, motivo, fecha)
        SELECT id, 'SUSPENSION', '{MotivoNoApta}', '2027-02-15T13:30:00' FROM cirugias WHERE folio = '{SuspendidaNoApta}';
        """;
}
