using Quirofano.Api.Test.Helpers;

namespace Quirofano.Web.Test.BaseDatos;

/// <summary>Una cirugía por cada estado y avance, para la guía del siguiente paso y la ficha (QX-19).</summary>
public static class GuiaWebPrueba
{
    public const string Sala = "SALA-WG72";
    public const string SinEquipo = "QX-W-7201";
    public const string SinEncargado = "QX-W-7202";
    public const string PorVerificar = "QX-W-7203";
    public const string ProgramadaApta = "QX-W-7204";
    public const string SinEntrada = "QX-W-7205";
    public const string SinPausa = "QX-W-7206";
    public const string SinConteo = "QX-W-7207";
    public const string SinSalida = "QX-W-7208";
    public const string SinTerminar = "QX-W-7209";
    public const string SinNota = "QX-W-7210";
    public const string SinEntrega = "QX-W-7211";
    public const string Completa = "QX-W-7212";
    public const string Suspendida = "QX-W-7213";
    public const string Cancelada = "QX-W-7214";
    public const string SuspendidaNoApta = "QX-W-7215";

    /// <summary>Como lo guarda la verificación no apta: con los puntos que fallaron.</summary>
    private const string MotivoNoApta =
        "Verificación preoperatoria no apta. Puntos no cumplidos: ALERGIAS_REVISADAS, AYUNO_CUMPLIDO.";

    public static readonly string Sql = $"""
        INSERT INTO salas (clave_sala, nombre, tipo, estado) VALUES ('{Sala}', 'Sala web de la guía', 'GENERAL', 'DISPONIBLE');
        CREATE TEMPORARY TABLE guia (folio text, estado text, dia int, equipo boolean, encargado boolean, apta boolean, fases int);
        INSERT INTO guia VALUES
            ('{SinEquipo}', 'PROGRAMADA', 1, false, false, false, 0),
            ('{SinEncargado}', 'PROGRAMADA', 2, true, false, false, 0),
            ('{PorVerificar}', 'PROGRAMADA', 3, true, true, false, 0),
            ('{ProgramadaApta}', 'PROGRAMADA', 4, true, true, true, 0),
            ('{SinEntrada}', 'EN_PREPARACION', 5, true, true, true, 0),
            ('{SinPausa}', 'EN_PREPARACION', 6, true, true, true, 1),
            ('{SinConteo}', 'EN_CURSO', 7, true, true, true, 2),
            ('{SinSalida}', 'EN_CURSO', 8, true, true, true, 2),
            ('{SinTerminar}', 'EN_CURSO', 9, true, true, true, 3),
            ('{SinNota}', 'TERMINADA', 10, true, true, true, 3),
            ('{SinEntrega}', 'TERMINADA', 11, true, true, true, 3),
            ('{Completa}', 'TERMINADA', 12, true, true, true, 3),
            ('{Suspendida}', 'SUSPENDIDA', 13, true, true, false, 0),
            ('{Cancelada}', 'CANCELADA', 14, false, false, false, 0),
            ('{SuspendidaNoApta}', 'SUSPENDIDA', 15, true, true, false, 0);
        INSERT INTO solicitudes_cirugia (folio, modulo_origen, folio_referencia, paciente_uuid, procedimiento_id,
            diagnostico, cie10, tipo_cirugia, requiere_sangre, estado, fecha_solicitud)
        SELECT 'QX-SOL-' || g.folio, 'CE', 'REF-' || g.folio, gen_random_uuid(), p.id, 'Apendicitis aguda', 'K35.8',
               'ELECTIVA', false, 'PROGRAMADA', '2027-03-01T10:00:00'
        FROM guia g, procedimientos p WHERE p.clave_procedimiento = 'PRC-001';
        INSERT INTO cirugias (folio, sala_id, estado, solicitud_id, inicio_programado, fin_programado,
            encargado_verificacion, motivo_cancelacion)
        SELECT g.folio, sa.id, g.estado, so.id, timestamp '2027-03-01 08:00' + g.dia * interval '1 day',
               timestamp '2027-03-01 09:00' + g.dia * interval '1 day',
               CASE WHEN g.encargado THEN '{TokenSeguridad.Personal(CuentasWebPrueba.Circulante)}' END,
               CASE WHEN g.estado = 'CANCELADA' THEN 'DECISION_MEDICA' END
        FROM guia g
        JOIN salas sa ON sa.clave_sala = '{Sala}'
        JOIN solicitudes_cirugia so ON so.folio = 'QX-SOL-' || g.folio;
        INSERT INTO equipo_quirurgico (cirugia_id, personal_uuid, rol, nombre_completo)
        SELECT c.id, gen_random_uuid(), r.rol, 'Persona de la guía'
        FROM guia g JOIN cirugias c ON c.folio = g.folio
        CROSS JOIN (VALUES ('CIRUJANO'), ('ANESTESIOLOGO'), ('CIRCULANTE')) AS r (rol)
        WHERE g.equipo;
        INSERT INTO verificaciones_preoperatorias (cirugia_id, resultado, identidad, resumen_clinico, sangre, responsable, registrada_en)
        SELECT c.id, 'APTA', 'CONFIRMADO', 'CONFIRMADO', 'NO_REQUERIDO', '{TokenSeguridad.Personal(CuentasWebPrueba.Circulante)}', '2027-03-01T07:00:00'
        FROM guia g JOIN cirugias c ON c.folio = g.folio WHERE g.apta;
        INSERT INTO fases_cirugia_segura (cirugia_id, fase, responsable, registrada_en)
        SELECT c.id, f.fase, 'circulante', '2027-03-01T07:30:00'
        FROM guia g JOIN cirugias c ON c.folio = g.folio
        JOIN (VALUES (1, 'ENTRADA'), (2, 'PAUSA_QUIRURGICA'), (3, 'SALIDA')) AS f (orden, fase) ON f.orden <= g.fases;
        INSERT INTO conteos_quirurgicos (cirugia_id, gasas_entregadas, gasas_contadas, instrumental_entregado,
            instrumental_contado, instrumental_no_utilizado, responsable, registrado_en)
        SELECT id, 10, 10, 5, 5, 0, 'circulante', '2027-03-01T08:40:00' FROM cirugias
        WHERE folio IN ('{SinSalida}', '{SinTerminar}', '{SinNota}', '{SinEntrega}', '{Completa}');
        INSERT INTO movimientos_cirugia (cirugia_id, tipo, motivo, fecha)
        SELECT id, 'SUSPENSION', 'FALTA_DE_PERSONAL', '2027-03-01T09:00:00' FROM cirugias WHERE folio = '{Suspendida}';
        INSERT INTO movimientos_cirugia (cirugia_id, tipo, motivo, fecha)
        SELECT id, 'SUSPENSION', '{MotivoNoApta}', '2027-03-01T09:00:00' FROM cirugias WHERE folio = '{SuspendidaNoApta}';

        UPDATE cirugias SET folio_banco_sangre = 'BS-WEB-7208', folio_reserva_cama = 'PH-RES-7208' WHERE folio = '{SinSalida}';
        INSERT INTO anestesias (cirugia_id, tipo_anestesia, clasificacion_asa, hora_inicio, anestesiologo_uuid,
            folio_documento, responsable, registrada_en)
        SELECT id, 'GENERAL', 2, '2027-03-09T08:05:00', gen_random_uuid(), 'EC-ANE-7208', 'anestesia', '2027-03-09T08:10:00'
        FROM cirugias WHERE folio = '{SinSalida}';
        INSERT INTO incidencias_cirugia (cirugia_id, numero, tipo, descripcion, ocurrio_en, autor_uuid, folio_documento,
            responsable, registrada_en)
        SELECT id, 1, 'OTRA', 'Incidencia de la guía', '2027-03-09T08:12:00', gen_random_uuid(), 'EC-INC-7208',
               'cirujano', '2027-03-09T08:14:00'
        FROM cirugias WHERE folio = '{SinSalida}';
        INSERT INTO despachos_farmacia (cirugia_id, folio_referencia, folio_despacho, estado_farmacia, anestesiologo_uuid,
            alergias_validadas, responsable, solicitado_en)
        SELECT id, 'QX-MED-GUIA', 'FAR-DES-7208', 'PENDIENTE', gen_random_uuid(), true, 'anestesia', '2027-03-09T08:15:00'
        FROM cirugias WHERE folio = '{SinSalida}';
        INSERT INTO estudios_imagen (cirugia_id, estudio, indicaciones, cirujano_uuid, folio_imagenologia, responsable, solicitado_en)
        SELECT id, 'FLUOROSCOPIA', 'Control', gen_random_uuid(), 'IMG-7208', 'cirujano', '2027-03-09T08:20:00'
        FROM cirugias WHERE folio = '{SinSalida}';
        INSERT INTO notas_postoperatorias (cirugia_id, procedimiento_realizado, hallazgos, sangrado_ml, complicaciones,
            cirujano_uuid, folio_documento, responsable, registrada_en)
        SELECT id, 'Apendicectomía', 'Apéndice', 50, 'Ninguna', gen_random_uuid(), 'EC-NOTA-' || folio, 'cirujano', '2027-03-01T10:00:00'
        FROM cirugias WHERE folio IN ('{SinEntrega}', '{Completa}');
        INSERT INTO entregas_recuperacion (cirugia_id, folio_ingreso, tipo_anestesia, indicaciones, entregado_por_uuid,
            hora_salida_sala, responsable)
        SELECT id, 'PH-ING-7212', 'GENERAL', 'Vigilar', gen_random_uuid(), '2027-03-13T09:10:00', 'circulante'
        FROM cirugias WHERE folio = '{Completa}';
        DROP TABLE guia;
        """;
}
