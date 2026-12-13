namespace Quirofano.Api.Domain.POCOS;

/// <summary>El pedido que se manda a Almacén como solicitud de insumos (ENV-011).</summary>
public sealed record SolicitudInsumos(Guid BorradorId, List<PartidaInsumo> Partidas);

public sealed record PartidaInsumo(string Clave, int Cantidad);

/// <summary>Con lo que Almacén identifica la solicitud que recibió.</summary>
public sealed record SolicitudRecibida(Guid Id, string Folio);
