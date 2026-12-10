using Quirofano.Api.Domain.POCOS;

namespace Quirofano.Api.Presenters.Interfaces;

/// <summary>Cliente de la API de Trabajo Social (ENV-003 y ENV-004).</summary>
public interface ITrabajoSocialCliente
{
    /// <summary>La persona del personal (QX-05.2); el valor es null si Trabajo Social respondió 404.</summary>
    Task<RespuestaModulo<PersonaPersonal>> ConsultarPersonalAsync(Guid personalUuid, CancellationToken cancelacion);

    /// <summary>Identidad del paciente (QX-06.2, ENV-003); el valor es null si Trabajo Social respondió 404.</summary>
    Task<RespuestaModulo<IdentidadPaciente>> ConsultarIdentidadAsync(Guid pacienteUuid, string folioCirugia, CancellationToken cancelacion);
}
