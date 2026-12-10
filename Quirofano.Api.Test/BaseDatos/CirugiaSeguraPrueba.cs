namespace Quirofano.Api.Test.BaseDatos;

/// <summary>
/// Cirugías de prueba de la lista de cirugía segura (QX-07). Cada escenario usa su propia
/// cirugía, en su propio horario de la sala SALA-T07, para que el orden de las pruebas no importe.
/// </summary>
public static class CirugiaSeguraPrueba
{
    public const string Sala = "SALA-T07";

    /// <summary>En preparación, sin fases: recorre la lista completa (QX-07.1).</summary>
    public const string Completa = "QX-T-0701";

    /// <summary>En preparación, sin fases (QX-07.2 y validaciones de la entrada).</summary>
    public const string SinEntrada = "QX-T-0702";

    /// <summary>En preparación, con la entrada (QX-07.3 y QX-07.4).</summary>
    public const string ConEntrada = "QX-T-0703";

    /// <summary>En curso, con entrada y pausa (QX-07.4 de la pausa).</summary>
    public const string ConPausa = "QX-T-0704";

    /// <summary>Programada, todavía sin verificación preoperatoria.</summary>
    public const string Programada = "QX-T-0705";

    /// <summary>En curso, con entrada y pausa (QX-07.5).</summary>
    public const string Conteo = "QX-T-0706";

    /// <summary>En curso, con las tres fases y la cuenta correcta (QX-07.6).</summary>
    public const string ListaParaTerminar = "QX-T-0707";

    /// <summary>En curso, sin salida y con la cuenta correcta.</summary>
    public const string SinSalida = "QX-T-0708";

    /// <summary>En curso, con las tres fases y una gasa faltante.</summary>
    public const string GasaFaltante = "QX-T-0709";

    /// <summary>En curso, con las tres fases y sin conteo.</summary>
    public const string SinConteo = "QX-T-0710";

    /// <summary>En preparación, con la entrada: la pausa falla a mitad del guardado (rollback).</summary>
    public const string Rollback = "QX-T-0711";

    public const string Responsable = "prueba-semilla";

    public const string Sql = $"""
        INSERT INTO salas (clave_sala, nombre, tipo, estado) VALUES ('{Sala}', 'Sala de prueba de cirugía segura', 'GENERAL', 'EN_USO');
        INSERT INTO solicitudes_cirugia (folio, modulo_origen, folio_referencia, paciente_uuid, procedimiento_id,
            diagnostico, cie10, tipo_cirugia, requiere_sangre, estado, fecha_solicitud)
        SELECT 'QX-SOL-' || v.folio, 'CE', 'REF-' || v.folio, ('0193a5b0-0000-7000-8000-00000000d' || right(v.folio, 3))::uuid,
               p.id, 'Diagnóstico de prueba', 'K80.1', 'ELECTIVA', false, 'PROGRAMADA', '2026-12-08T10:00:00'
        FROM (VALUES ('{Completa}'), ('{SinEntrada}'), ('{ConEntrada}'), ('{ConPausa}'), ('{Programada}'), ('{Conteo}'),
            ('{ListaParaTerminar}'), ('{SinSalida}'), ('{GasaFaltante}'), ('{SinConteo}'), ('{Rollback}')) AS v (folio)
        JOIN procedimientos p ON p.clave_procedimiento = 'PRC-001';
        INSERT INTO cirugias (folio, sala_id, estado, solicitud_id, inicio_programado, fin_programado)
        SELECT v.folio, sa.id, v.estado, so.id,
               '2026-12-10T00:00:00'::timestamp + make_interval(hours => v.hora),
               '2026-12-10T00:00:00'::timestamp + make_interval(hours => v.hora + 1)
        FROM (VALUES
            ('{Completa}', 'EN_PREPARACION', 1), ('{SinEntrada}', 'EN_PREPARACION', 2), ('{ConEntrada}', 'EN_PREPARACION', 3),
            ('{ConPausa}', 'EN_CURSO', 4), ('{Programada}', 'PROGRAMADA', 5), ('{Conteo}', 'EN_CURSO', 6),
            ('{ListaParaTerminar}', 'EN_CURSO', 7), ('{SinSalida}', 'EN_CURSO', 8), ('{GasaFaltante}', 'EN_CURSO', 9),
            ('{SinConteo}', 'EN_CURSO', 10), ('{Rollback}', 'EN_PREPARACION', 11)
        ) AS v (folio, estado, hora)
        JOIN salas sa ON sa.clave_sala = '{Sala}'
        JOIN solicitudes_cirugia so ON so.folio = 'QX-SOL-' || v.folio;
        INSERT INTO fases_cirugia_segura (cirugia_id, fase, responsable, registrada_en)
        SELECT c.id, v.fase, '{Responsable}', '2026-12-10T01:00:00'
        FROM (VALUES
            ('{ConEntrada}', 'ENTRADA'), ('{Rollback}', 'ENTRADA'),
            ('{ConPausa}', 'ENTRADA'), ('{ConPausa}', 'PAUSA_QUIRURGICA'),
            ('{Conteo}', 'ENTRADA'), ('{Conteo}', 'PAUSA_QUIRURGICA'),
            ('{SinSalida}', 'ENTRADA'), ('{SinSalida}', 'PAUSA_QUIRURGICA'),
            ('{ListaParaTerminar}', 'ENTRADA'), ('{ListaParaTerminar}', 'PAUSA_QUIRURGICA'), ('{ListaParaTerminar}', 'SALIDA'),
            ('{GasaFaltante}', 'ENTRADA'), ('{GasaFaltante}', 'PAUSA_QUIRURGICA'), ('{GasaFaltante}', 'SALIDA'),
            ('{SinConteo}', 'ENTRADA'), ('{SinConteo}', 'PAUSA_QUIRURGICA'), ('{SinConteo}', 'SALIDA')
        ) AS v (folio, fase)
        JOIN cirugias c ON c.folio = v.folio;
        INSERT INTO conteos_quirurgicos (cirugia_id, gasas_entregadas, gasas_contadas, instrumental_entregado,
            instrumental_contado, instrumental_no_utilizado, responsable, registrado_en)
        SELECT c.id, v.gasas, v.contadas, 40, 40, 6, '{Responsable}', '2026-12-10T01:30:00'
        FROM (VALUES ('{ListaParaTerminar}', 20, 20), ('{SinSalida}', 20, 20), ('{GasaFaltante}', 20, 19)) AS v (folio, gasas, contadas)
        JOIN cirugias c ON c.folio = v.folio;
        """;
}
