namespace Quirofano.Api.Test.BaseDatos;

/// <summary>Una cirugía en cada estado para los casos comunes (QX-C); ningún rechazo las cambia.</summary>
public static class CasosComunesPrueba
{
    public const string BaseDatos = "quirofano_pruebas_casos_comunes";
    public const string Sala = "SALA-QXC";

    public const string Programada = "QX-T-2901";
    public const string EnPreparacion = "QX-T-2902";
    public const string Suspendida = "QX-T-2903";
    public const string Terminada = "QX-T-2904";
    public const string Cancelada = "QX-T-2905";
    public const string EnCurso = "QX-T-2906";

    public const string SolicitudPendiente = "QX-SOL-T-2907";

    public const string CirujanoUuid = "0193a5b0-0000-7000-8000-000000002901";
    public const string AnestesiologoUuid = "0193a5b0-0000-7000-8000-000000002902";
    public const string CirculanteUuid = "0193a5b0-0000-7000-8000-000000002903";

    public const string Sql = $"""
        INSERT INTO salas (clave_sala, nombre, tipo, estado) VALUES ('{Sala}', 'Sala de los casos comunes', 'GENERAL', 'DISPONIBLE');
        INSERT INTO solicitudes_cirugia (folio, modulo_origen, folio_referencia, paciente_uuid, procedimiento_id,
            diagnostico, cie10, tipo_cirugia, requiere_sangre, componente_sangre, unidades_sangre, estado, fecha_solicitud)
        SELECT v.folio, 'URG', 'REF-' || v.folio, gen_random_uuid(), p.id, 'Diagnóstico de prueba', 'K35.8',
               'URGENTE', true, 'ERITROCITOS', 2, v.estado, '2026-12-08T10:00:00'
        FROM (VALUES ('QX-SOL-{Programada}', 'PROGRAMADA'), ('QX-SOL-{EnPreparacion}', 'PROGRAMADA'),
                     ('QX-SOL-{Suspendida}', 'PROGRAMADA'), ('QX-SOL-{Terminada}', 'PROGRAMADA'),
                     ('QX-SOL-{Cancelada}', 'PROGRAMADA'), ('QX-SOL-{EnCurso}', 'PROGRAMADA'),
                     ('{SolicitudPendiente}', 'SOLICITADA')) AS v (folio, estado)
        JOIN procedimientos p ON p.clave_procedimiento = 'PRC-001';
        INSERT INTO cirugias (folio, sala_id, estado, solicitud_id, inicio_programado, fin_programado, folio_banco_sangre, motivo_cancelacion)
        SELECT v.folio, sa.id, v.estado, so.id,
               '2027-06-01T00:00:00'::timestamp + make_interval(hours => v.hora),
               '2027-06-01T00:00:00'::timestamp + make_interval(hours => v.hora + 1), 'SOL-' || v.folio, v.motivo
        FROM (VALUES ('{Programada}', 'PROGRAMADA', 0, NULL), ('{EnPreparacion}', 'EN_PREPARACION', 2, NULL),
                     ('{Suspendida}', 'SUSPENDIDA', 4, NULL), ('{Terminada}', 'TERMINADA', 6, NULL),
                     ('{Cancelada}', 'CANCELADA', 8, 'DECISION_MEDICA'), ('{EnCurso}', 'EN_CURSO', 10, NULL)) AS v (folio, estado, hora, motivo)
        JOIN salas sa ON sa.clave_sala = '{Sala}'
        JOIN solicitudes_cirugia so ON so.folio = 'QX-SOL-' || v.folio;
        INSERT INTO equipo_quirurgico (cirugia_id, personal_uuid, rol, nombre_completo)
        SELECT c.id, e.persona::uuid, e.rol, e.nombre
        FROM cirugias c
        CROSS JOIN (VALUES ('{CirujanoUuid}', 'CIRUJANO', 'Cirujano común'),
                           ('{AnestesiologoUuid}', 'ANESTESIOLOGO', 'Anestesiólogo común'),
                           ('{CirculanteUuid}', 'CIRCULANTE', 'Circulante común')) AS e (persona, rol, nombre);
        """;
}
