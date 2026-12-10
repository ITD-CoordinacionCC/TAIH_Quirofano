using Quirofano.Api.Domain.POCOS;

namespace Quirofano.Api.Presenters.Interfaces;

/// <summary>Cliente de la API de Expediente Clínico (ENV-001).</summary>
public interface IExpedienteCliente
{
    /// <summary>Resumen clínico del paciente (QX-06.3); el valor es null si Expediente respondió 404.</summary>
    Task<RespuestaModulo<ResumenClinico>> ConsultarResumenAsync(Guid pacienteUuid, CancellationToken cancelacion);
}
