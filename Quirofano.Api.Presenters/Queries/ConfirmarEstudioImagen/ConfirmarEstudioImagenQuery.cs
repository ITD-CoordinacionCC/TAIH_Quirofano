using MediatR;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Presenters.Resultados;

namespace Quirofano.Api.Presenters.Queries.ConfirmarEstudioImagen;

/// <summary>QX-12.2: confirma con Imagenología que recibió el estudio y sabe qué se le pidió.</summary>
public sealed record ConfirmarEstudioImagenQuery(string FolioCirugia, string FolioImagenologia)
    : IRequest<Resultado<ConfirmacionEstudioImagenResponse>>;
