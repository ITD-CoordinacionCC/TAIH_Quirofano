namespace Quirofano.Api.Domain.POCOS;

/// <summary>ENV-012: el material usado que se avisa a Almacén (POST api/consumos).</summary>
public sealed record ConsumoAlmacen(Guid ClaveOrigen, string FolioReferencia, string ClaveArticulo, int Cantidad);

/// <summary>ENV-009: la unidad de sangre usada que se avisa a Banco de Sangre, con la hora en UTC.</summary>
public sealed record TransfusionSangre(string FolioEntrega, Guid UnidadUid, Guid IdOperacionOrigen, DateTime InformadoEnUtc);
