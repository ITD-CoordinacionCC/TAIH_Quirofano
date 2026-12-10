using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Quirofano.Api.Domain.POCOS;
using Quirofano.Api.Presenters.Interfaces;

namespace Quirofano.Api.Infraestructura.Clientes;

/// <summary>Expediente Clínico: resumen clínico del paciente (ENV-001).</summary>
public sealed class ExpedienteCliente(HttpClient cliente) : ClienteModulo(cliente), IExpedienteCliente
{
    public Task<RespuestaModulo<ResumenClinico>> ConsultarResumenAsync(Guid pacienteUuid, CancellationToken cancelacion) =>
        EnviarAsync(new HttpRequestMessage(HttpMethod.Get, $"api/pacientes/{pacienteUuid}/resumen-clinico"), InterpretarAsync, cancelacion);

    /// <summary>
    /// 404: el paciente no tiene expediente (valor null). Una lista que no viene se toma vacía y los
    /// campos que no se conocen se ignoran (ENV-001). Cualquier otra falla es "sin respuesta".
    /// </summary>
    private static async Task<RespuestaModulo<ResumenClinico>> InterpretarAsync(HttpResponseMessage respuesta, CancellationToken cancelacion)
    {
        if (respuesta.StatusCode == HttpStatusCode.NotFound)
        {
            return RespuestaModulo<ResumenClinico>.Exito(null);
        }

        if (!respuesta.IsSuccessStatusCode)
        {
            return RespuestaModulo<ResumenClinico>.SinRespuesta();
        }

        try
        {
            var resumen = (await respuesta.Content.ReadFromJsonAsync<Respuesta>(cancelacion))?.Data?.Attributes;
            return resumen is null
                ? RespuestaModulo<ResumenClinico>.SinRespuesta()
                : RespuestaModulo<ResumenClinico>.Exito(new ResumenClinico(
                    resumen.GrupoSanguineo, resumen.Rh, resumen.Alergias ?? [], resumen.Diagnosticos ?? [], resumen.MedicamentosActuales ?? []));
        }
        catch (JsonException)
        {
            return RespuestaModulo<ResumenClinico>.SinRespuesta();
        }
    }

    private sealed record Respuesta(Datos? Data);

    private sealed record Datos(Resumen? Attributes);

    private sealed record Resumen(
        string? GrupoSanguineo, string? Rh, List<Alergia>? Alergias, List<Diagnostico>? Diagnosticos, List<Medicamento>? MedicamentosActuales);
}
