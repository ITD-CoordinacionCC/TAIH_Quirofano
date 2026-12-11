using MediatR;
using Quirofano.Api.Domain.dtos.requests;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Presenters.Resultados;

namespace Quirofano.Api.Presenters.Commands.PedirReposicion;

/// <summary>QX-18.1: el jefe de quirófano pide a Almacén la reposición de material e instrumental.</summary>
public sealed record PedirReposicionCommand(RegistrarRequisicionRequest Datos, string Usuario) : IRequest<Resultado<RequisicionResponse>>;
