using Quirofano.Api.Test.Helpers;

namespace Quirofano.Api.Test.BaseDatos;

/// <summary>
/// Cirugías de prueba para reprogramar, suspender o cancelar (QX-04), cada escenario con la suya,
/// en las salas SALA-T14 y SALA-T15. Todas vienen de solicitudes de Consulta Externa, con el folio
/// de solicitud "QX-SOL-" más el folio de la cirugía. Las que piden sangre traen su folio de Banco
/// de Sangre.
/// </summary>
public static class MovimientosPrueba
{
    public const string Sala = "SALA-T14";
    public const string OtraSala = "SALA-T15";

    /// <summary>Programada: se cambia a la otra sala.</summary>
    public const string Reprogramar = "QX-T-0401";

    /// <summary>Programada en la otra sala el 22 de diciembre de 08:00 a 10:00.</summary>
    public const string Ocupante = "QX-T-0402";

    /// <summary>Programada: se intenta mover encima del ocupante.</summary>
    public const string Empalme = "QX-T-0403";

    /// <summary>Programada: los rechazos no la cambian.</summary>
    public const string SinCambios = "QX-T-0404";

    public const string EnCurso = "QX-T-0405";

    /// <summary>Programada, con sangre pedida.</summary>
    public const string Suspender = "QX-T-0406";

    /// <summary>En preparación, sin sangre pedida.</summary>
    public const string SuspenderSinSangre = "QX-T-0407";

    /// <summary>Programada, con sangre pedida.</summary>
    public const string Cancelar = "QX-T-0408";

    /// <summary>Suspendida: Banco de Sangre ya liberó su sangre.</summary>
    public const string CancelarSuspendida = "QX-T-0409";

    /// <summary>Programada; Banco de Sangre ya entregó toda su sangre.</summary>
    public const string SangreEntregada = "QX-T-0410";

    /// <summary>Programada; Banco de Sangre no responde a su cancelación.</summary>
    public const string BancoCaido = "QX-T-0411";

    public const string RollbackReprogramar = "QX-T-0412";
    public const string RollbackSuspender = "QX-T-0413";
    public const string RollbackCancelar = "QX-T-0414";

    /// <summary>Programadas; empiezan mientras Banco de Sangre responde.</summary>
    public const string CambiaAlSuspender = "QX-T-0415";
    public const string CambiaAlCancelar = "QX-T-0416";

    /// <summary>Prefijo de los folios de Banco de Sangre con los que la cirugía empieza durante la llamada.</summary>
    public const string FolioSangreCambia = "SOL-T-CAMBIA";

    public static string FolioSangre(string folioCirugia) => "SOL-" + folioCirugia;

    /// <summary>Folio del pedido urgente (QX-11) de las cirugías con sangre que se suspenden o se cancelan.</summary>
    public static string FolioAdicional(string folioCirugia) => "SOL-ADIC-" + folioCirugia;

    public static string Solicitud(string folioCirugia) => "QX-SOL-" + folioCirugia;

    public const string Sql = $"""
        INSERT INTO salas (clave_sala, nombre, tipo, estado) VALUES
            ('{Sala}', 'Sala de prueba de la reprogramación', 'GENERAL', 'DISPONIBLE'),
            ('{OtraSala}', 'Otra sala de prueba de la reprogramación', 'GENERAL', 'DISPONIBLE');
        INSERT INTO solicitudes_cirugia (folio, modulo_origen, folio_referencia, paciente_uuid, procedimiento_id,
            diagnostico, cie10, tipo_cirugia, requiere_sangre, componente_sangre, unidades_sangre, estado, fecha_solicitud)
        SELECT 'QX-SOL-' || v.folio, 'CE', 'REF-' || v.folio, gen_random_uuid(), p.id, 'Diagnóstico de prueba', 'K35.8',
               'ELECTIVA', v.sangre IS NOT NULL, CASE WHEN v.sangre IS NULL THEN NULL ELSE 'ERITROCITOS' END,
               CASE WHEN v.sangre IS NULL THEN NULL ELSE 1 END, 'PROGRAMADA', '2026-12-08T10:00:00'
        FROM (VALUES
            ('{Reprogramar}', NULL), ('{Ocupante}', NULL), ('{Empalme}', NULL), ('{SinCambios}', NULL), ('{EnCurso}', NULL),
            ('{Suspender}', 'SOL-{Suspender}'), ('{SuspenderSinSangre}', NULL), ('{Cancelar}', 'SOL-{Cancelar}'),
            ('{CancelarSuspendida}', 'SOL-{CancelarSuspendida}'), ('{SangreEntregada}', '{ModulosFalsos.FolioSangreEntregada}'),
            ('{BancoCaido}', '{ModulosFalsos.FolioSangreCaido}'), ('{RollbackReprogramar}', NULL),
            ('{RollbackSuspender}', 'SOL-{RollbackSuspender}'), ('{RollbackCancelar}', 'SOL-{RollbackCancelar}'),
            ('{CambiaAlSuspender}', '{FolioSangreCambia}-1'), ('{CambiaAlCancelar}', '{FolioSangreCambia}-2')) AS v (folio, sangre)
        JOIN procedimientos p ON p.clave_procedimiento = 'PRC-001';
        INSERT INTO cirugias (folio, sala_id, estado, solicitud_id, inicio_programado, fin_programado, folio_banco_sangre)
        SELECT v.folio, sa.id, v.estado, so.id, v.inicio::timestamp, v.inicio::timestamp + make_interval(hours => v.horas),
               CASE WHEN so.requiere_sangre THEN v.sangre END
        FROM (VALUES
            ('{Reprogramar}', '{Sala}', 'PROGRAMADA', '2026-12-20T08:00:00', 1, NULL),
            ('{Ocupante}', '{OtraSala}', 'PROGRAMADA', '2026-12-22T08:00:00', 2, NULL),
            ('{Empalme}', '{Sala}', 'PROGRAMADA', '2026-12-22T12:00:00', 1, NULL),
            ('{SinCambios}', '{Sala}', 'PROGRAMADA', '2026-12-23T08:00:00', 1, NULL),
            ('{EnCurso}', '{Sala}', 'EN_CURSO', '2026-12-10T01:00:00', 2, NULL),
            ('{Suspender}', '{Sala}', 'PROGRAMADA', '2026-12-24T08:00:00', 1, 'SOL-{Suspender}'),
            ('{SuspenderSinSangre}', '{Sala}', 'EN_PREPARACION', '2026-12-10T03:00:00', 1, NULL),
            ('{Cancelar}', '{Sala}', 'PROGRAMADA', '2026-12-24T10:00:00', 1, 'SOL-{Cancelar}'),
            ('{CancelarSuspendida}', '{Sala}', 'SUSPENDIDA', '2026-12-24T10:00:00', 1, 'SOL-{CancelarSuspendida}'),
            ('{SangreEntregada}', '{Sala}', 'PROGRAMADA', '2026-12-24T12:00:00', 1, '{ModulosFalsos.FolioSangreEntregada}'),
            ('{BancoCaido}', '{Sala}', 'PROGRAMADA', '2026-12-24T14:00:00', 1, '{ModulosFalsos.FolioSangreCaido}'),
            ('{RollbackReprogramar}', '{Sala}', 'PROGRAMADA', '2026-12-26T08:00:00', 1, NULL),
            ('{RollbackSuspender}', '{Sala}', 'PROGRAMADA', '2026-12-26T10:00:00', 1, 'SOL-{RollbackSuspender}'),
            ('{RollbackCancelar}', '{Sala}', 'PROGRAMADA', '2026-12-26T12:00:00', 1, 'SOL-{RollbackCancelar}'),
            ('{CambiaAlSuspender}', '{Sala}', 'PROGRAMADA', '2026-12-26T14:00:00', 1, '{FolioSangreCambia}-1'),
            ('{CambiaAlCancelar}', '{Sala}', 'PROGRAMADA', '2026-12-26T16:00:00', 1, '{FolioSangreCambia}-2')
        ) AS v (folio, sala, estado, inicio, horas, sangre)
        JOIN salas sa ON sa.clave_sala = v.sala
        JOIN solicitudes_cirugia so ON so.folio = 'QX-SOL-' || v.folio;
        INSERT INTO pedidos_sangre_adicionales (cirugia_id, componente, unidades, folio_banco_sangre, responsable, solicitado_en)
        SELECT c.id, 'PLAQUETAS', 2, 'SOL-ADIC-' || c.folio, 'prueba-sangre', '2026-12-09T10:00:00'
        FROM cirugias c
        WHERE c.folio IN ('{Suspender}', '{Cancelar}');
        """;
}
