using Quirofano.Api.Domain.POCOS;

namespace Quirofano.Api.Presenters.Interfaces;

/// <summary>Cliente de la API de Expediente Clínico (ENV-001 y ENV-002).</summary>
public interface IExpedienteCliente
{
    /// <summary>Resumen clínico del paciente (QX-06.3); el valor es null si Expediente respondió 404.</summary>
    Task<RespuestaModulo<ResumenClinico>> ConsultarResumenAsync(Guid pacienteUuid, CancellationToken cancelacion);

    /// <summary>Guarda un documento en el expediente (ENV-002); el valor es el folio que le dio Expediente.</summary>
    Task<RespuestaModulo<string>> RegistrarDocumentoAsync(DocumentoClinico documento, CancellationToken cancelacion);
}
