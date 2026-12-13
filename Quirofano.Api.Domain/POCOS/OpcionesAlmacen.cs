namespace Quirofano.Api.Domain.POCOS;

/// <summary>Con qué se identifica Quirófano en sus solicitudes de insumos (Modulos:Almacen).</summary>
public sealed class OpcionesAlmacen
{
    public string ModuloOrigen { get; init; } = string.Empty;

    /// <summary>El área de Quirófano, como la tiene registrada Almacén.</summary>
    public Guid AreaSolicitanteId { get; init; }
}
