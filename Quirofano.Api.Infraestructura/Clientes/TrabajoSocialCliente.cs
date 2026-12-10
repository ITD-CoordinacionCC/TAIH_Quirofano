using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Quirofano.Api.Domain.POCOS;
using Quirofano.Api.Presenters.Interfaces;

namespace Quirofano.Api.Infraestructura.Clientes;

/// <summary>Trabajo Social: identidad del paciente (ENV-003) y consulta de una persona del personal (ENV-004).</summary>
public sealed class TrabajoSocialCliente(HttpClient cliente) : ClienteModulo(cliente), ITrabajoSocialCliente
{
    public const string RutaPersonal = "api/personal";

    public Task<RespuestaModulo<PersonaPersonal>> ConsultarPersonalAsync(Guid personalUuid, CancellationToken cancelacion) =>
        EnviarAsync(new HttpRequestMessage(HttpMethod.Get, $"{RutaPersonal}/{personalUuid}"), InterpretarAsync, cancelacion);

    public Task<RespuestaModulo<IdentidadPaciente>> ConsultarIdentidadAsync(
        Guid pacienteUuid, string folioCirugia, CancellationToken cancelacion) =>
        EnviarAsync(
            new HttpRequestMessage(
                HttpMethod.Get,
                $"api/pacientes/{pacienteUuid}/identidad-consentimiento?folioReferencia={Uri.EscapeDataString(folioCirugia)}"),
            InterpretarIdentidadAsync,
            cancelacion);

    /// <summary>
    /// 404: el paciente no existe y la identidad no se confirma (valor null). Los consentimientos que
    /// no vengan se toman como lista vacía (ENV-003). Cualquier otra falla es "sin respuesta".
    /// </summary>
    private static async Task<RespuestaModulo<IdentidadPaciente>> InterpretarIdentidadAsync(
        HttpResponseMessage respuesta, CancellationToken cancelacion)
    {
        if (respuesta.StatusCode == HttpStatusCode.NotFound)
        {
            return RespuestaModulo<IdentidadPaciente>.Exito(null);
        }

        if (!respuesta.IsSuccessStatusCode)
        {
            return RespuestaModulo<IdentidadPaciente>.SinRespuesta();
        }

        try
        {
            var identidad = (await respuesta.Content.ReadFromJsonAsync<RespuestaIdentidad>(cancelacion))?.Data?.Attributes;
            return identidad is null
                ? RespuestaModulo<IdentidadPaciente>.SinRespuesta()
                : RespuestaModulo<IdentidadPaciente>.Exito(
                    new IdentidadPaciente(identidad.NombreCompleto, identidad.Curp, identidad.Consentimientos ?? []));
        }
        catch (JsonException)
        {
            return RespuestaModulo<IdentidadPaciente>.SinRespuesta();
        }
    }

    /// <summary>
    /// 404: la persona no existe (valor null). Un 200 sin la persona, o cualquier otra falla, es
    /// "sin respuesta".
    /// </summary>
    private static async Task<RespuestaModulo<PersonaPersonal>> InterpretarAsync(HttpResponseMessage respuesta, CancellationToken cancelacion)
    {
        if (respuesta.StatusCode == HttpStatusCode.NotFound)
        {
            return RespuestaModulo<PersonaPersonal>.Exito(null);
        }

        if (!respuesta.IsSuccessStatusCode)
        {
            return RespuestaModulo<PersonaPersonal>.SinRespuesta();
        }

        try
        {
            var persona = (await respuesta.Content.ReadFromJsonAsync<Respuesta>(cancelacion))?.Data?.Attributes;
            return persona is { PersonalUuid: not null, NombreCompleto: not null, Activo: not null }
                ? RespuestaModulo<PersonaPersonal>.Exito(new PersonaPersonal(persona.PersonalUuid.Value, persona.NombreCompleto, persona.Activo.Value))
                : RespuestaModulo<PersonaPersonal>.SinRespuesta();
        }
        catch (JsonException)
        {
            return RespuestaModulo<PersonaPersonal>.SinRespuesta();
        }
    }

    private sealed record RespuestaIdentidad(DatosIdentidad? Data);

    private sealed record DatosIdentidad(Identidad? Attributes);

    private sealed record Identidad(string? NombreCompleto, string? Curp, List<Consentimiento>? Consentimientos);

    private sealed record Respuesta(Datos? Data);

    private sealed record Datos(Persona? Attributes);

    private sealed record Persona(Guid? PersonalUuid, string? NombreCompleto, bool? Activo);
}
