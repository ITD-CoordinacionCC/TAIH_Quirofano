namespace Quirofano.Api.Domain.POCOS;

/// <summary>Pedido de sangre para una cirugía (ENV-006).</summary>
public sealed record PedidoSangre(Guid UidSolicitudOrigen, Guid UidPaciente, string Componente, int Cantidad, string Prioridad);
