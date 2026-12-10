namespace Quirofano.Api.Domain.POCOS;

/// <summary>Reserva de la cama de recuperación (ENV-014). La fecha va en hora local sin zona.</summary>
public sealed record PedidoCama(Guid ClaveOrigen, string FolioCirugia, Guid PacienteUuid, DateTime FechaIngresoEstimada);
