using System.Text.Json.Nodes;
using Quirofano.Api.Test.Helpers;

namespace Quirofano.Api.Test.BaseDatos;

/// <summary>
/// Solicitudes de prueba (QX-02) y el cuerpo de una solicitud válida de REC-001, que cada caso
/// modifica. Cada escenario usa su propio folio o paciente, para que el orden no importe.
/// </summary>
public static class SolicitudesPrueba
{
    public const string FechaEsperada = "2026-12-10T02:00:00";
    public const string PacienteConSolicitud = "0193a5b0-0000-7000-8000-0000000000b1";
    public const string FolioActiva = "QX-SOL-2026-900001";
    public const string FolioRechazadaDelPaciente = "QX-SOL-2026-900002";
    public const string FolioParaRechazarJefe = "QX-SOL-2026-900003";
    public const string FolioParaRechazarCirujano = "QX-SOL-2026-900006";
    public const string FolioYaRechazada = "QX-SOL-2026-900004";
    public const string FolioSinCambios = "QX-SOL-2026-900005";

    public const string Sql = $"""
        INSERT INTO solicitudes_cirugia (folio, modulo_origen, folio_referencia, paciente_uuid, procedimiento_id,
            diagnostico, cie10, tipo_cirugia, requiere_sangre, estado, motivo_rechazo, fecha_solicitud)
        SELECT v.folio, 'CE', v.referencia, v.paciente::uuid, p.id, 'Diagnóstico de prueba', 'K35.8', 'ELECTIVA', false,
               v.estado, v.motivo, '2026-12-09T10:00:00'
        FROM (VALUES
            ('{FolioActiva}', 'CE-T-0001', '{PacienteConSolicitud}', 'SOLICITADA', NULL),
            ('{FolioRechazadaDelPaciente}', 'CE-T-0002', '{PacienteConSolicitud}', 'RECHAZADA', 'Rechazada de prueba'),
            ('{FolioParaRechazarJefe}', 'CE-T-0003', '0193a5b0-0000-7000-8000-0000000000b3', 'SOLICITADA', NULL),
            ('{FolioYaRechazada}', 'CE-T-0004', '0193a5b0-0000-7000-8000-0000000000b4', 'RECHAZADA', 'Rechazada de prueba'),
            ('{FolioSinCambios}', 'CE-T-0005', '0193a5b0-0000-7000-8000-0000000000b5', 'SOLICITADA', NULL),
            ('{FolioParaRechazarCirujano}', 'CE-T-0006', '0193a5b0-0000-7000-8000-0000000000b6', 'SOLICITADA', NULL)
        ) AS v (folio, referencia, paciente, estado, motivo)
        CROSS JOIN procedimientos p
        WHERE p.clave_procedimiento = 'PRC-001';
        """;

    /// <summary>
    /// Solicitud válida con un paciente nuevo, más los cambios "campo=json" separados por ';'. Un
    /// campo sin "=" se quita del cuerpo. Regresa el cuerpo y el paciente que lleva.
    /// </summary>
    public static (StringContent Cuerpo, string Paciente) Crear(string moduloOrigen, string folioReferencia, string cambios = "")
    {
        var atributos = new JsonObject
        {
            ["moduloOrigen"] = moduloOrigen,
            ["folioReferencia"] = folioReferencia,
            ["pacienteUuid"] = Guid.NewGuid().ToString(),
            ["medicoSolicitanteUuid"] = "a1b2c3d4-e5f6-4a7b-8c9d-0e1f2a3b4c5d",
            ["claveProcedimiento"] = "PRC-002",
            ["diagnostico"] = "Colecistitis crónica litiásica",
            ["cie10"] = "K80.1",
            ["tipoCirugia"] = "ELECTIVA",
            ["edadPaciente"] = 47,
            ["pacienteEmbarazada"] = false,
            ["requiereSangre"] = false,
            ["componenteSangre"] = null,
            ["unidadesSangre"] = null,
        };
        foreach (var cambio in cambios.Split(';', StringSplitOptions.RemoveEmptyEntries))
        {
            var partes = cambio.Split('=', 2);
            if (partes.Length == 1)
            {
                atributos.Remove(partes[0]);
                continue;
            }

            atributos[partes[0]] = JsonNode.Parse(partes[1]);
        }

        var cuerpo = new JsonObject { ["data"] = new JsonObject { ["type"] = "solicitudCirugia", ["attributes"] = atributos } };
        return (ApiCliente.Json(cuerpo.ToJsonString()), atributos["pacienteUuid"]?.ToString() ?? string.Empty);
    }

    public static StringContent Motivo(string motivo) => ApiCliente.Json(new JsonObject
    {
        ["data"] = new JsonObject { ["type"] = "solicitudCirugia", ["attributes"] = new JsonObject { ["motivo"] = motivo } },
    }.ToJsonString());
}
