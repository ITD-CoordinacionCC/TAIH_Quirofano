namespace Quirofano.Api.Domain.dtos.responses;

/// <summary>Estado de la cirugía, si tiene reserva de sangre y los pedidos urgentes que se le han hecho (QX-11).</summary>
public sealed record SangreCirugiaResponse(string FolioCirugia, string EstadoCirugia, bool TieneReserva, List<PedidoSangreResponse> Pedidos);

/// <summary>Pedido urgente de sangre durante la cirugía, con el folio que dio Banco de Sangre (QX-11.1).</summary>
public sealed record PedidoSangreResponse(
    string FolioCirugia, string Componente, int Unidades, string FolioBancoSangre, string Responsable, DateTime SolicitadoEn);
