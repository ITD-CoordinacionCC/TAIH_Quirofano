using Quirofano.Api.Test.Helpers;

namespace Quirofano.Api.Test.BaseDatos;

/// <summary>
/// Solicitudes y cirugías de prueba de la programación (QX-03). Cada escenario usa su propia
/// solicitud, paciente y horario, para que el orden de las pruebas no importe. La hora de las
/// pruebas es 2026-12-10T02:00:00 local (Reloj.Inicio en America/Mexico_City).
/// </summary>
public static class ProgramacionPrueba
{
    public const string SalaOcupada = "SALA-T04";
    public const string FolioCirugiaOcupada = "QX-T-0101";
    public const string FolioSolicitudProgramada = "QX-SOL-T-0101";
    public const string FolioCancelada = "QX-SOL-2026-700010";
    public const string FolioDeHos = "QX-SOL-2026-700021";

    public const string Programar = "QX-SOL-2026-700001";
    public const string PacienteProgramar = "0193a5b0-0000-7000-8000-00000000c001";
    public const string SangreUrgente = "QX-SOL-2026-700002";
    public const string PacienteSangreUrgente = "0193a5b0-0000-7000-8000-00000000c002";
    public const string SangreElectiva = "QX-SOL-2026-700003";
    public const string PacienteSangreElectiva = "0193a5b0-0000-7000-8000-00000000c003";
    public const string Hospitalizado = "QX-SOL-2026-700004";
    public const string Duracion60 = "QX-SOL-2026-700005";
    public const string Duracion120 = "QX-SOL-2026-700011";
    public const string Traslape = "QX-SOL-2026-700006";
    public const string Envolvente = "QX-SOL-2026-700007";
    public const string SobreCancelada = "QX-SOL-2026-700008";
    public const string Contigua = "QX-SOL-2026-700009";
    public const string BancoCaido = "QX-SOL-2026-700012";
    public const string BancoSinConexion = "QX-SOL-2026-700013";
    public const string BancoTiempoAgotado = "QX-SOL-2026-700014";
    public const string BancoRespuestaInvalida = "QX-SOL-2026-700015";
    public const string PisoCaido = "QX-SOL-2026-700016";
    public const string PisoSinFolio = "QX-SOL-2026-700017";
    public const string Rollback = "QX-SOL-2026-700020";
    public const string Cama = "QX-SOL-2026-700018";
    public const string PacienteCama = "0193a5b0-0000-7000-8000-00000000c018";

    public const string Sql = $"""
        INSERT INTO salas (clave_sala, nombre, tipo, estado) VALUES ('{SalaOcupada}', 'Sala de prueba ocupada', 'GENERAL', 'DISPONIBLE');
        INSERT INTO solicitudes_cirugia (folio, modulo_origen, folio_referencia, paciente_uuid, procedimiento_id,
            diagnostico, cie10, tipo_cirugia, requiere_sangre, componente_sangre, unidades_sangre, estado,
            motivo_rechazo, fecha_solicitud)
        SELECT v.folio, v.modulo, 'REF-' || right(v.folio, 6), v.paciente::uuid, p.id, 'Diagnóstico de prueba', 'K80.1',
               v.tipo, v.componente IS NOT NULL, v.componente, v.unidades, v.estado, v.motivo, '2026-12-09T10:00:00'
        FROM (VALUES
            ('{Programar}', 'CE', '{PacienteProgramar}', 'PRC-002', 'ELECTIVA', NULL, NULL, 'SOLICITADA', NULL),
            ('{SangreUrgente}', 'URG', '{PacienteSangreUrgente}', 'PRC-001', 'URGENTE', 'PLAQUETAS', 2, 'SOLICITADA', NULL),
            ('{SangreElectiva}', 'CE', '{PacienteSangreElectiva}', 'PRC-003', 'ELECTIVA', 'ERITROCITOS', 1, 'SOLICITADA', NULL),
            ('{Hospitalizado}', 'PH', '{ModulosFalsos.PacienteHospitalizado}', 'PRC-005', 'ELECTIVA', NULL, NULL, 'SOLICITADA', NULL),
            ('{Duracion60}', 'CE', '0193a5b0-0000-7000-8000-00000000c005', 'PRC-004', 'ELECTIVA', NULL, NULL, 'SOLICITADA', NULL),
            ('{Duracion120}', 'URG', '0193a5b0-0000-7000-8000-00000000c011', 'PRC-003', 'EMERGENCIA', NULL, NULL, 'SOLICITADA', NULL),
            ('{Traslape}', 'CE', '0193a5b0-0000-7000-8000-00000000c006', 'PRC-001', 'ELECTIVA', NULL, NULL, 'SOLICITADA', NULL),
            ('{Envolvente}', 'CE', '0193a5b0-0000-7000-8000-00000000c007', 'PRC-003', 'ELECTIVA', NULL, NULL, 'SOLICITADA', NULL),
            ('{SobreCancelada}', 'CE', '0193a5b0-0000-7000-8000-00000000c008', 'PRC-001', 'ELECTIVA', NULL, NULL, 'SOLICITADA', NULL),
            ('{Contigua}', 'CE', '0193a5b0-0000-7000-8000-00000000c009', 'PRC-005', 'ELECTIVA', NULL, NULL, 'SOLICITADA', NULL),
            ('{FolioCancelada}', 'CE', '0193a5b0-0000-7000-8000-00000000c010', 'PRC-001', 'ELECTIVA', NULL, NULL, 'CANCELADA', NULL),
            ('{BancoCaido}', 'URG', '{ModulosFalsos.PacienteBancoCaido}', 'PRC-001', 'URGENTE', 'PLAQUETAS', 1, 'SOLICITADA', NULL),
            ('{BancoSinConexion}', 'URG', '{ModulosFalsos.PacienteBancoSinConexion}', 'PRC-001', 'URGENTE', 'PLAQUETAS', 1, 'SOLICITADA', NULL),
            ('{BancoTiempoAgotado}', 'URG', '{ModulosFalsos.PacienteBancoTiempoAgotado}', 'PRC-001', 'URGENTE', 'PLAQUETAS', 1, 'SOLICITADA', NULL),
            ('{BancoRespuestaInvalida}', 'URG', '{ModulosFalsos.PacienteBancoRespuestaInvalida}', 'PRC-001', 'URGENTE', 'PLAQUETAS', 1, 'SOLICITADA', NULL),
            ('{PisoCaido}', 'CE', '{ModulosFalsos.PacientePisoCaido}', 'PRC-001', 'ELECTIVA', NULL, NULL, 'SOLICITADA', NULL),
            ('{PisoSinFolio}', 'CE', '{ModulosFalsos.PacientePisoSinFolio}', 'PRC-001', 'ELECTIVA', NULL, NULL, 'SOLICITADA', NULL),
            ('{Cama}', 'CE', '{PacienteCama}', 'PRC-002', 'ELECTIVA', NULL, NULL, 'SOLICITADA', NULL),
            ('{Rollback}', 'URG', '0193a5b0-0000-7000-8000-00000000c020', 'PRC-001', 'URGENTE', 'ERITROCITOS', 2, 'SOLICITADA', NULL),
            ('{FolioDeHos}', 'HOS', '0193a5b0-0000-7000-8000-00000000c021', 'PRC-001', 'ELECTIVA', NULL, NULL, 'RECHAZADA', 'Se atiende en piso.'),
            ('{FolioSolicitudProgramada}', 'CE', '0193a5b0-0000-7000-8000-00000000c101', 'PRC-001', 'ELECTIVA', NULL, NULL, 'PROGRAMADA', NULL),
            ('QX-SOL-T-0102', 'CE', '0193a5b0-0000-7000-8000-00000000c102', 'PRC-001', 'ELECTIVA', NULL, NULL, 'CANCELADA', NULL)
        ) AS v (folio, modulo, paciente, procedimiento, tipo, componente, unidades, estado, motivo)
        JOIN procedimientos p ON p.clave_procedimiento = v.procedimiento;
        INSERT INTO solicitudes_sangre_estabilizacion (solicitud_id, folio_banco_sangre, componente, solicitadas, entregadas, pendientes)
        SELECT id, 'BS-2026-000500', 'ERITROCITOS', 2, 1, 1 FROM solicitudes_cirugia WHERE folio = '{SangreUrgente}';
        INSERT INTO cirugias (folio, sala_id, estado, solicitud_id, inicio_programado, fin_programado, motivo_cancelacion)
        SELECT v.folio, sa.id, v.estado, so.id, v.inicio::timestamp, v.fin::timestamp,
               CASE WHEN v.estado = 'CANCELADA' THEN 'DECISION_MEDICA' END
        FROM (VALUES
            ('{FolioCirugiaOcupada}', 'PROGRAMADA', '{FolioSolicitudProgramada}', '2026-12-15T09:00:00', '2026-12-15T10:00:00'),
            ('QX-T-0102', 'CANCELADA', 'QX-SOL-T-0102', '2026-12-15T12:00:00', '2026-12-15T13:00:00')
        ) AS v (folio, estado, solicitud, inicio, fin)
        JOIN salas sa ON sa.clave_sala = '{SalaOcupada}'
        JOIN solicitudes_cirugia so ON so.folio = v.solicitud;
        """;
}
