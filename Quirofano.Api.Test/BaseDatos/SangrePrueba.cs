using Quirofano.Api.Test.Helpers;

namespace Quirofano.Api.Test.BaseDatos;

/// <summary>
/// Cirugías de prueba del pedido urgente de sangre (QX-11), cada escenario con la suya, en la sala
/// SALA-T16. Las que tienen reserva llevan el folio "SOL-" más el folio de la cirugía.
/// </summary>
public static class SangrePrueba
{
    public const string Sala = "SALA-T16";

    /// <summary>En curso, con reserva.</summary>
    public const string EnCurso = "QX-T-1101";

    /// <summary>En preparación, con reserva: se le piden dos veces.</summary>
    public const string EnPreparacion = "QX-T-1102";

    /// <summary>En curso, con reserva: los rechazos no la cambian.</summary>
    public const string SinCambios = "QX-T-1103";

    /// <summary>En curso, sin reserva de sangre.</summary>
    public const string SinReserva = "QX-T-1104";

    public const string Programada = "QX-T-1105";

    /// <summary>En curso; Banco de Sangre no responde a su reserva.</summary>
    public const string BancoCaido = "QX-T-1106";

    public static string FolioReserva(string folioCirugia) => "SOL-" + folioCirugia;

    public const string Sql = $"""
        INSERT INTO salas (clave_sala, nombre, tipo, estado) VALUES ('{Sala}', 'Sala de prueba de la sangre', 'GENERAL', 'DISPONIBLE');
        INSERT INTO solicitudes_cirugia (folio, modulo_origen, folio_referencia, paciente_uuid, procedimiento_id,
            diagnostico, cie10, tipo_cirugia, requiere_sangre, componente_sangre, unidades_sangre, estado, fecha_solicitud)
        SELECT 'QX-SOL-' || v.folio, 'URG', 'REF-' || v.folio, gen_random_uuid(), p.id, 'Diagnóstico de prueba', 'K35.8',
               'URGENTE', v.reserva IS NOT NULL, CASE WHEN v.reserva IS NULL THEN NULL ELSE 'ERITROCITOS' END,
               CASE WHEN v.reserva IS NULL THEN NULL ELSE 2 END, 'PROGRAMADA', '2026-12-08T10:00:00'
        FROM (VALUES ('{EnCurso}', 'SOL-{EnCurso}'), ('{EnPreparacion}', 'SOL-{EnPreparacion}'), ('{SinCambios}', 'SOL-{SinCambios}'),
                     ('{SinReserva}', NULL), ('{Programada}', 'SOL-{Programada}'), ('{BancoCaido}', '{ModulosFalsos.FolioSangreCaido}'))
            AS v (folio, reserva)
        JOIN procedimientos p ON p.clave_procedimiento = 'PRC-001';
        INSERT INTO cirugias (folio, sala_id, estado, solicitud_id, inicio_programado, fin_programado, folio_banco_sangre)
        SELECT v.folio, sa.id, v.estado, so.id,
               '2026-12-11T00:00:00'::timestamp + make_interval(hours => v.hora),
               '2026-12-11T00:00:00'::timestamp + make_interval(hours => v.hora + 1), v.reserva
        FROM (VALUES ('{EnCurso}', 'EN_CURSO', 0, 'SOL-{EnCurso}'), ('{EnPreparacion}', 'EN_PREPARACION', 1, 'SOL-{EnPreparacion}'),
                     ('{SinCambios}', 'EN_CURSO', 2, 'SOL-{SinCambios}'), ('{SinReserva}', 'EN_CURSO', 3, NULL),
                     ('{Programada}', 'PROGRAMADA', 4, 'SOL-{Programada}'), ('{BancoCaido}', 'EN_CURSO', 5, '{ModulosFalsos.FolioSangreCaido}'))
            AS v (folio, estado, hora, reserva)
        JOIN salas sa ON sa.clave_sala = '{Sala}'
        JOIN solicitudes_cirugia so ON so.folio = 'QX-SOL-' || v.folio;
        """;
}
