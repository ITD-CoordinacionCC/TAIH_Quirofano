using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Quirofano.Api.Domain.POCOS;
using Quirofano.Api.Presenters.Interfaces;

namespace Quirofano.Api.Infraestructura.Clientes;

/// <summary>Expediente Clínico: resumen clínico del paciente (ENV-001) y documentos del expediente (ENV-002).</summary>
public sealed class ExpedienteCliente(HttpClient cliente) : ClienteModulo(cliente), IExpedienteCliente
{
    public const string RutaDocumentos = "api/documentos-clinicos";
    private const string TipoDocumento = "documentoClinico";
    private const string ModuloOrigen = "QX";

    /// <summary>
    /// 201, o 200 si el documento ya existía, con su folioDocumento. Un 400 o cualquier otra falla
    /// es "sin respuesta": los datos ya se validaron antes de enviarlos.
    /// </summary>
    public Task<RespuestaModulo<string>> RegistrarDocumentoAsync(DocumentoClinico documento, CancellationToken cancelacion) =>
        EnviarAsync(
            new HttpRequestMessage(HttpMethod.Post, RutaDocumentos)
            {
                Content = JsonContent.Create(new PeticionDocumento(new DatosDocumento(TipoDocumento, new Documento(
                    documento.TipoDocumento,
                    ModuloOrigen,
                    documento.FolioReferencia,
                    documento.PacienteUuid,
                    documento.AutorPersonalUuid,
                    documento.FechaHora,
                    documento.Contenido)))),
            },
            InterpretarDocumentoAsync,
            cancelacion);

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

    private static async Task<RespuestaModulo<string>> InterpretarDocumentoAsync(HttpResponseMessage respuesta, CancellationToken cancelacion)
    {
        if (!respuesta.IsSuccessStatusCode)
        {
            return RespuestaModulo<string>.SinRespuesta();
        }

        try
        {
            var folio = (await respuesta.Content.ReadFromJsonAsync<RespuestaDocumento>(cancelacion))?.Data?.Attributes?.FolioDocumento;
            return string.IsNullOrWhiteSpace(folio) ? RespuestaModulo<string>.SinRespuesta() : RespuestaModulo<string>.Exito(folio);
        }
        catch (JsonException)
        {
            return RespuestaModulo<string>.SinRespuesta();
        }
    }

    private sealed record PeticionDocumento(DatosDocumento Data);

    private sealed record DatosDocumento(string Type, Documento Attributes);

    /// <summary>contenido va como object para que se serialice con su tipo real (cada documento tiene el suyo).</summary>
    private sealed record Documento(
        string TipoDocumento, string ModuloOrigen, string FolioReferencia, Guid PacienteUuid, Guid AutorPersonalUuid, DateTime FechaHora, object Contenido);

    private sealed record RespuestaDocumento(DatosRespuestaDocumento? Data);

    private sealed record DatosRespuestaDocumento(FolioRespuesta? Attributes);

    private sealed record FolioRespuesta(string? FolioDocumento);

    private sealed record Respuesta(Datos? Data);

    private sealed record Datos(Resumen? Attributes);

    private sealed record Resumen(
        string? GrupoSanguineo, string? Rh, List<Alergia>? Alergias, List<Diagnostico>? Diagnosticos, List<Medicamento>? MedicamentosActuales);
}
