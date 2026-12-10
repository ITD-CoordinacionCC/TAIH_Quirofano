using Quirofano.Api.Domain.POCOS;

namespace Quirofano.Api.Presenters.Interfaces;

/// <summary>Imagenología: estudios de imagen durante la cirugía (ENV-016 y ENV-017).</summary>
public interface IImagenologiaCliente
{
    /// <summary>ENV-016: el valor es el folioSolicitud que da Imagenología.</summary>
    Task<RespuestaModulo<string>> SolicitarEstudioAsync(SolicitudEstudioImagen solicitud, CancellationToken cancelacion);

    /// <summary>ENV-017: el valor es null si Imagenología no conoce el folio (404).</summary>
    Task<RespuestaModulo<EstadoEstudioImagen>> ConsultarEstudioAsync(string folioSolicitud, CancellationToken cancelacion);
}
