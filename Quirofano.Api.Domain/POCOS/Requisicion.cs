namespace Quirofano.Api.Domain.POCOS;

/// <summary>Lo que se manda a Almacén en ENV-011.</summary>
public sealed record RequisicionParaAlmacen(Guid ClaveOrigen, Guid SolicitanteUuid, List<ArticuloParaAlmacen> Articulos);

public sealed record ArticuloParaAlmacen(string ClaveArticulo, int Cantidad, string Unidad);

/// <summary>Lo que responde Almacén al recibir la requisición: su folio y estado.</summary>
public sealed record RequisicionRecibida(string FolioRequisicion, string Estado);
