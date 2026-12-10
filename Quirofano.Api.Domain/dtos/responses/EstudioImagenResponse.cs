namespace Quirofano.Api.Domain.dtos.responses;

/// <summary>Estudio de imagen pedido durante la cirugía, con el folio de Imagenología (QX-12.1).</summary>
public sealed record EstudioImagenResponse(
    string FolioCirugia, string Estudio, string Indicaciones, Guid CirujanoUuid, string FolioImagenologia, string Responsable, DateTime SolicitadoEn);

/// <summary>La cirugía, sus cirujanos (quien pide) y los estudios que se le han pedido a Imagenología (QX-12).</summary>
public sealed record EstudiosImagenCirugiaResponse(
    string FolioCirugia, string EstadoCirugia, List<IntegranteEquipoResponse> Cirujanos, List<EstudioImagenResponse> Estudios);

/// <summary>
/// QX-12.2: lo que Imagenología tiene del estudio (ENV-017). Recibida es false si Imagenología no
/// lo conoce; Coincide, si el estudio que tiene es el que se pidió.
/// </summary>
public sealed record ConfirmacionEstudioImagenResponse(
    string FolioCirugia,
    string FolioImagenologia,
    string EstudioPedido,
    bool Recibida,
    string? EstudioRecibido,
    string? EstadoImagenologia,
    DateTime? FechaActualizacion,
    bool Coincide);
