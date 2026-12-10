namespace Quirofano.Web.Models;

/// <summary>Estado de la cirugía, si tiene reserva de sangre y sus pedidos urgentes (QX-11).</summary>
public sealed record SangreCirugiaModel(string FolioCirugia, string EstadoCirugia, bool TieneReserva, List<PedidoSangreModel> Pedidos);

/// <summary>Pedido urgente de sangre con el folio que dio Banco de Sangre (QX-11.1).</summary>
public sealed record PedidoSangreModel(
    string FolioCirugia, string Componente, int Unidades, string FolioBancoSangre, string Responsable, DateTime SolicitadoEn);
