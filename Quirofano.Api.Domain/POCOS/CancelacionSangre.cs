namespace Quirofano.Api.Domain.POCOS;

/// <summary>ENV-007: POST api/v1/solicitudes/{folio}/cancelacion a Banco de Sangre, JSON sin "data".</summary>
public sealed record CancelacionSangre(Guid UidCancelacionOrigen, string Motivo);
