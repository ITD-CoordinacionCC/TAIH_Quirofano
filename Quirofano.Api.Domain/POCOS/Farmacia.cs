namespace Quirofano.Api.Domain.POCOS;

/// <summary>La cirugía para la que se piden medicamentos, con lo que Farmacia necesita de ella (ENV-010).</summary>
public sealed class CirugiaParaDespacho
{
    /// <summary>Interno: nunca sale de la API.</summary>
    public long Id { get; init; }

    public string Folio { get; init; } = string.Empty;

    public string Estado { get; init; } = string.Empty;

    public Guid PacienteUuid { get; init; }

    public string ClaveSala { get; init; } = string.Empty;

    /// <summary>
    /// La última verificación preoperatoria tuvo el resumen clínico de Expediente y el encargado
    /// confirmó que revisó las alergias.
    /// </summary>
    public bool AlergiasValidadas { get; init; }
}

/// <summary>ENV-010: el pedido que se manda a Farmacia.</summary>
public sealed record PedidoFarmacia(
    string FolioReferencia, Guid PacienteUuid, Guid PersonalUuid, string ClaveSala, bool AlergiasValidadas,
    List<MedicamentoPedido> Medicamentos);

public sealed record MedicamentoPedido(string ClaveMedicamento, string Dosis, string ViaAdministracion, int Cantidad);

/// <summary>Lo que contesta Farmacia: el folio del despacho y su estado.</summary>
public sealed record DespachoRecibido(string FolioDespacho, string Estado);

/// <summary>Lo que respondió Farmacia: el despacho, o el detalle con el que rechazó los datos.</summary>
public sealed record DespachoRespondido(DespachoRecibido? Recibido, string? Detalle);
