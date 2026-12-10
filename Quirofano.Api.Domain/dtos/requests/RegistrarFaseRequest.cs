namespace Quirofano.Api.Domain.dtos.requests;

/// <summary>Atributos de POST api/interna/cirugias/{folioCirugia}/cirugia-segura/{fase} (QX-07.1).</summary>
public sealed record RegistrarFaseRequest(List<string>? PuntosConfirmados);
