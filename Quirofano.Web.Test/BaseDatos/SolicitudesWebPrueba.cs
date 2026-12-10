namespace Quirofano.Web.Test.BaseDatos;

/// <summary>Solicitudes de prueba de la Web (QX-02.5).</summary>
public static class SolicitudesWebPrueba
{
    public const string ParaRechazar = "QX-SOL-2026-800001";
    public const string SinCambios = "QX-SOL-2026-800002";
    public const string YaRechazada = "QX-SOL-2026-800003";
    public const string ParaProgramar = "QX-SOL-2026-800004";

    public const string Sql = $"""
        INSERT INTO solicitudes_cirugia (folio, modulo_origen, folio_referencia, paciente_uuid, procedimiento_id,
            diagnostico, cie10, tipo_cirugia, requiere_sangre, componente_sangre, unidades_sangre, estado,
            motivo_rechazo, fecha_solicitud)
        SELECT v.folio, 'URG', v.referencia, v.paciente::uuid, p.id, 'Apendicitis aguda', 'K35.8', 'URGENTE',
               v.sangre, v.componente, v.unidades, v.estado, v.motivo, '2026-12-10T07:15:00'
        FROM (VALUES
            ('{ParaRechazar}', 'URG-W-0001', '0193a5b0-0000-7000-8000-0000000000d1', false, NULL, NULL, 'SOLICITADA', NULL),
            ('{SinCambios}', 'URG-W-0002', '0193a5b0-0000-7000-8000-0000000000d2', true, 'PLAQUETAS', 2, 'SOLICITADA', NULL),
            ('{YaRechazada}', 'URG-W-0003', '0193a5b0-0000-7000-8000-0000000000d3', false, NULL, NULL, 'RECHAZADA', 'Rechazada de prueba'),
            ('{ParaProgramar}', 'URG-W-0004', '0193a5b0-0000-7000-8000-0000000000d4', false, NULL, NULL, 'SOLICITADA', NULL)
        ) AS v (folio, referencia, paciente, sangre, componente, unidades, estado, motivo)
        CROSS JOIN procedimientos p
        WHERE p.clave_procedimiento = 'PRC-001';
        INSERT INTO solicitudes_sangre_estabilizacion (solicitud_id, folio_banco_sangre, componente, solicitadas, entregadas, pendientes)
        SELECT id, 'BS-2026-000777', 'PLAQUETAS', 2, 1, 1 FROM solicitudes_cirugia WHERE folio = '{SinCambios}';
        """;
}
