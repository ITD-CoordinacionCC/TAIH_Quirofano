using MediatR;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Presenters.Resultados;

namespace Quirofano.Api.Presenters.Commands.RegistrarFase;

/// <summary>QX-07.1 a QX-07.4: registrar una fase de la lista de cirugía segura.</summary>
/// <param name="Responsable">El client_id de quien registra (el sub del token).</param>
public sealed record RegistrarFaseCommand(string FolioCirugia, string Fase, List<string>? PuntosConfirmados, string Responsable)
    : IRequest<Resultado<FaseRegistradaResponse>>;
