using Quirofano.Api.Test.Helpers;

namespace Quirofano.Web.Test.BaseDatos;

/// <summary>Cirugías de prueba de la página de estudios de imagen (QX-12), cada escenario con la suya.</summary>
public static class ImagenWebPrueba
{
    public const string Sala = "SALA-WI12";

    /// <summary>En curso: se pide desde la página.</summary>
    public const string ParaPedir = "QX-W-1201";

    /// <summary>En curso: los rechazos no la cambian.</summary>
    public const string SinCambios = "QX-W-1202";

    /// <summary>En curso, con dos estudios para confirmar: uno coincide y el otro no.</summary>
    public const string ConEstudios = "QX-W-1203";

    public const string Terminada = "QX-W-1204";

    public const string FolioCoincide = ModulosFalsos.FolioImagenFluoroscopia + "-W1203";
    public const string FolioNoCoincide = ModulosFalsos.FolioImagenRadiografia + "-W1203";

    public const string CirujanoUuid = "0193a5b0-0000-7000-8000-00000000a201";
    public const string NombreCirujano = "Cirujano web de imagen";

    public const string Sql = $"""
        INSERT INTO salas (clave_sala, nombre, tipo, estado) VALUES ('{Sala}', 'Sala web de imagen', 'GENERAL', 'DISPONIBLE');
        INSERT INTO solicitudes_cirugia (folio, modulo_origen, folio_referencia, paciente_uuid, procedimiento_id,
            diagnostico, cie10, tipo_cirugia, requiere_sangre, estado, fecha_solicitud)
        SELECT 'QX-SOL-' || v.folio, 'URG', 'REF-' || v.folio, gen_random_uuid(), p.id, 'Fractura de fémur', 'S72.0',
               'URGENTE', false, 'PROGRAMADA', '2026-12-08T10:00:00'
        FROM (VALUES ('{ParaPedir}'), ('{SinCambios}'), ('{ConEstudios}'), ('{Terminada}')) AS v (folio)
        JOIN procedimientos p ON p.clave_procedimiento = 'PRC-001';
        INSERT INTO cirugias (folio, sala_id, estado, solicitud_id, inicio_programado, fin_programado)
        SELECT v.folio, sa.id, v.estado, so.id, v.inicio::timestamp, v.inicio::timestamp + interval '1 hour'
        FROM (VALUES ('{ParaPedir}', 'EN_CURSO', '2026-12-11T08:00:00'), ('{SinCambios}', 'EN_CURSO', '2026-12-11T10:00:00'),
                     ('{ConEstudios}', 'EN_CURSO', '2026-12-11T12:00:00'), ('{Terminada}', 'TERMINADA', '2026-12-11T14:00:00'))
            AS v (folio, estado, inicio)
        JOIN salas sa ON sa.clave_sala = '{Sala}'
        JOIN solicitudes_cirugia so ON so.folio = 'QX-SOL-' || v.folio;
        INSERT INTO equipo_quirurgico (cirugia_id, personal_uuid, rol, nombre_completo)
        SELECT c.id, '{CirujanoUuid}', 'CIRUJANO', '{NombreCirujano}'
        FROM cirugias c
        WHERE c.folio LIKE 'QX-W-12%';
        INSERT INTO estudios_imagen (cirugia_id, estudio, indicaciones, cirujano_uuid, folio_imagenologia, responsable, solicitado_en)
        SELECT c.id, 'FLUOROSCOPIA', 'Control de reducción', '{CirujanoUuid}', f.folio, 'prueba-web-imagen', '2026-12-10T01:00:00'
        FROM cirugias c
        CROSS JOIN (VALUES ('{FolioCoincide}'), ('{FolioNoCoincide}')) AS f (folio)
        WHERE c.folio = '{ConEstudios}';
        """;
}
