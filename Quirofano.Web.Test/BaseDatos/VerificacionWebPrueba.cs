using Quirofano.Api.Test.Helpers;

namespace Quirofano.Web.Test.BaseDatos;

/// <summary>Cirugías de prueba de la página de verificación preoperatoria (QX-06), cada escenario con la suya.</summary>
public static class VerificacionWebPrueba
{
    public const string Sala = "SALA-W06";

    /// <summary>Programada, sin encargado: el jefe se lo asigna desde la página.</summary>
    public const string ParaAsignar = "QX-W-0601";

    /// <summary>Programada, con la circulante de encargada: todo cumplido.</summary>
    public const string Apta = "QX-W-0602";

    /// <summary>Programada, con la circulante de encargada: un punto no cumplido.</summary>
    public const string NoApta = "QX-W-0603";

    /// <summary>Programada, con la circulante de encargada: los rechazos no la cambian.</summary>
    public const string SinCambios = "QX-W-0604";

    public const string NombreCirculante = "Circulante de la verificación";

    public static readonly string Sql = $"""
        INSERT INTO salas (clave_sala, nombre, tipo, estado) VALUES ('{Sala}', 'Sala web de la verificación', 'GENERAL', 'DISPONIBLE');
        INSERT INTO solicitudes_cirugia (folio, modulo_origen, folio_referencia, paciente_uuid, procedimiento_id,
            diagnostico, cie10, tipo_cirugia, requiere_sangre, componente_sangre, unidades_sangre, estado, fecha_solicitud)
        SELECT 'QX-SOL-' || v.folio, 'CE', 'REF-' || v.folio, gen_random_uuid(), p.id, 'Diagnóstico de prueba', 'K35.8',
               'ELECTIVA', true, 'ERITROCITOS', 2, 'PROGRAMADA', '2026-12-08T10:00:00'
        FROM (VALUES ('{ParaAsignar}'), ('{Apta}'), ('{NoApta}'), ('{SinCambios}')) AS v (folio)
        JOIN procedimientos p ON p.clave_procedimiento = 'PRC-001';
        INSERT INTO cirugias (folio, sala_id, estado, solicitud_id, inicio_programado, fin_programado, encargado_verificacion)
        SELECT v.folio, sa.id, 'PROGRAMADA', so.id, v.inicio::timestamp, v.inicio::timestamp + interval '1 hour', v.encargado
        FROM (VALUES ('{ParaAsignar}', '2026-12-22T09:00:00', NULL),
                     ('{Apta}', '2026-12-22T10:00:00', '{TokenSeguridad.Personal(CuentasWebPrueba.Circulante)}'),
                     ('{NoApta}', '2026-12-22T11:00:00', '{TokenSeguridad.Personal(CuentasWebPrueba.Circulante)}'),
                     ('{SinCambios}', '2026-12-22T12:00:00', '{TokenSeguridad.Personal(CuentasWebPrueba.Circulante)}')) AS v (folio, inicio, encargado)
        JOIN salas sa ON sa.clave_sala = '{Sala}'
        JOIN solicitudes_cirugia so ON so.folio = 'QX-SOL-' || v.folio;
        INSERT INTO equipo_quirurgico (cirugia_id, personal_uuid, rol, nombre_completo)
        SELECT c.id, '{TokenSeguridad.Personal(CuentasWebPrueba.Circulante)}'::uuid, 'CIRCULANTE', '{NombreCirculante}'
        FROM cirugias c WHERE c.folio IN ('{ParaAsignar}', '{Apta}', '{NoApta}', '{SinCambios}');
        """;
}
