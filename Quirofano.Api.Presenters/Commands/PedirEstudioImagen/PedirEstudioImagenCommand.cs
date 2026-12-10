using MediatR;
using Quirofano.Api.Domain.dtos.requests;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Presenters.Resultados;

namespace Quirofano.Api.Presenters.Commands.PedirEstudioImagen;

/// <summary>QX-12.1: el cirujano pide a Imagenología una fluoroscopía o una radiografía portátil durante la cirugía.</summary>
/// <param name="Usuario">El client_id de quien pide (el sub del token).</param>
public sealed record PedirEstudioImagenCommand(string FolioCirugia, PedirEstudioImagenRequest Datos, string Usuario)
    : IRequest<Resultado<EstudioImagenResponse>>;
