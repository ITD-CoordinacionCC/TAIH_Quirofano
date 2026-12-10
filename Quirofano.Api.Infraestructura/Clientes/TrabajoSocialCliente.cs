using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Quirofano.Api.Domain.POCOS;
using Quirofano.Api.Presenters.Interfaces;

namespace Quirofano.Api.Infraestructura.Clientes;

/// <summary>Trabajo Social: consulta de una persona del personal (ENV-004).</summary>
public sealed class TrabajoSocialCliente(HttpClient cliente) : ClienteModulo(cliente), ITrabajoSocialCliente
{
    public const string RutaPersonal = "api/personal";

    public Task<RespuestaModulo<PersonaPersonal>> ConsultarPersonalAsync(Guid personalUuid, CancellationToken cancelacion) =>
        EnviarAsync(new HttpRequestMessage(HttpMethod.Get, $"{RutaPersonal}/{personalUuid}"), InterpretarAsync, cancelacion);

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

    private sealed record Respuesta(Datos? Data);

    private sealed record Datos(Persona? Attributes);

    private sealed record Persona(Guid? PersonalUuid, string? NombreCompleto, bool? Activo);
}
