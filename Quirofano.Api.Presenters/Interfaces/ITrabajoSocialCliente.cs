using Quirofano.Api.Domain.POCOS;

namespace Quirofano.Api.Presenters.Interfaces;

/// <summary>Cliente de la API de Trabajo Social (ENV-004).</summary>
public interface ITrabajoSocialCliente
{
    /// <summary>La persona del personal (QX-05.2); el valor es null si Trabajo Social respondió 404.</summary>
    Task<RespuestaModulo<PersonaPersonal>> ConsultarPersonalAsync(Guid personalUuid, CancellationToken cancelacion);
}
