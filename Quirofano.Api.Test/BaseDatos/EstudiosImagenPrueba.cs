using Quirofano.Api.Test.Helpers;

namespace Quirofano.Api.Test.BaseDatos;

/// <summary>
/// Cirugías de prueba de los estudios de imagen (QX-12), cada escenario con la suya, en la sala
/// SALA-T17. Todas tienen de equipo a un cirujano y a un anestesiólogo.
/// </summary>
public static class EstudiosImagenPrueba
{
    public const string Sala = "SALA-T17";

    /// <summary>En curso: se le pide una fluoroscopía.</summary>
    public const string EnCurso = "QX-T-1201";

    /// <summary>En preparación: se le pide una radiografía portátil.</summary>
    public const string EnPreparacion = "QX-T-1202";

    /// <summary>En curso: los rechazos no la cambian.</summary>
    public const string SinCambios = "QX-T-1203";

    public const string Terminada = "QX-T-1204";

    /// <summary>En curso; Imagenología no responde a su paciente.</summary>
    public const string ImagenologiaCaida = "QX-T-1205";

    /// <summary>En curso, con estudios ya pedidos para confirmarlos (QX-12.2).</summary>
    public const string ConEstudios = "QX-T-1206";

    /// <summary>Imagenología tiene la fluoroscopía que se pidió.</summary>
    public const string FolioCoincide = ModulosFalsos.FolioImagenFluoroscopia + "-1206";

    /// <summary>Se pidió una fluoroscopía, pero Imagenología tiene una radiografía portátil.</summary>
    public const string FolioNoCoincide = ModulosFalsos.FolioImagenRadiografia + "-1206";

    /// <summary>Imagenología no conoce el folio.</summary>
    public const string FolioPerdido = "IMG-T-PERDIDO-1206";

    public const string CirujanoUuid = "0193a5b0-0000-7000-8000-000000001201";
    public const string AnestesiologoUuid = "0193a5b0-0000-7000-8000-000000001202";

    public const string Sql = $"""
        INSERT INTO salas (clave_sala, nombre, tipo, estado) VALUES ('{Sala}', 'Sala de prueba de imagen', 'GENERAL', 'DISPONIBLE');
        INSERT INTO solicitudes_cirugia (folio, modulo_origen, folio_referencia, paciente_uuid, procedimiento_id,
            diagnostico, cie10, tipo_cirugia, requiere_sangre, estado, fecha_solicitud)
        SELECT 'QX-SOL-' || v.folio, 'URG', 'REF-' || v.folio, coalesce(v.paciente::uuid, gen_random_uuid()), p.id,
               'Fractura de fémur', 'S72.0', 'URGENTE', false, 'PROGRAMADA', '2026-12-08T10:00:00'
        FROM (VALUES ('{EnCurso}', NULL), ('{EnPreparacion}', NULL), ('{SinCambios}', NULL), ('{Terminada}', NULL),
                     ('{ImagenologiaCaida}', '{ModulosFalsos.PacienteImagenologiaCaida}'), ('{ConEstudios}', NULL)) AS v (folio, paciente)
        JOIN procedimientos p ON p.clave_procedimiento = 'PRC-001';
        INSERT INTO cirugias (folio, sala_id, estado, solicitud_id, inicio_programado, fin_programado)
        SELECT v.folio, sa.id, v.estado, so.id,
               '2026-12-11T00:00:00'::timestamp + make_interval(hours => v.hora),
               '2026-12-11T00:00:00'::timestamp + make_interval(hours => v.hora + 1)
        FROM (VALUES ('{EnCurso}', 'EN_CURSO', 0), ('{EnPreparacion}', 'EN_PREPARACION', 1), ('{SinCambios}', 'EN_CURSO', 2),
                     ('{Terminada}', 'TERMINADA', 3), ('{ImagenologiaCaida}', 'EN_CURSO', 4), ('{ConEstudios}', 'EN_CURSO', 5))
            AS v (folio, estado, hora)
        JOIN salas sa ON sa.clave_sala = '{Sala}'
        JOIN solicitudes_cirugia so ON so.folio = 'QX-SOL-' || v.folio;
        INSERT INTO equipo_quirurgico (cirugia_id, personal_uuid, rol, nombre_completo)
        SELECT c.id, e.persona::uuid, e.rol, e.nombre
        FROM cirugias c
        CROSS JOIN (VALUES ('{CirujanoUuid}', 'CIRUJANO', 'Cirujano de imagen'),
                           ('{AnestesiologoUuid}', 'ANESTESIOLOGO', 'Anestesiólogo de imagen')) AS e (persona, rol, nombre)
        WHERE c.folio LIKE 'QX-T-12%';
        INSERT INTO estudios_imagen (cirugia_id, estudio, indicaciones, cirujano_uuid, folio_imagenologia, responsable, solicitado_en)
        SELECT c.id, 'FLUOROSCOPIA', 'Control de reducción', '{CirujanoUuid}', f.folio, 'prueba-imagen', '2026-12-10T01:00:00'
        FROM cirugias c
        CROSS JOIN (VALUES ('{FolioCoincide}'), ('{FolioNoCoincide}'), ('{FolioPerdido}'), ('{ModulosFalsos.FolioImagenCaida}')) AS f (folio)
        WHERE c.folio = '{ConEstudios}';
        """;
}
