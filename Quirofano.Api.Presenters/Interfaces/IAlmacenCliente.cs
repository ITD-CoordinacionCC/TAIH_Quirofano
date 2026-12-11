using Quirofano.Api.Domain.POCOS;

namespace Quirofano.Api.Presenters.Interfaces;

/// <summary>Almacén: aviso del material usado en la cirugía (ENV-012) y consulta de su catálogo (ENV-013).</summary>
public interface IAlmacenCliente
{
    /// <summary>El valor es el folioConsumo que da Almacén, o null si el artículo no existe (404).</summary>
    Task<RespuestaModulo<string>> AvisarConsumoAsync(ConsumoAlmacen consumo, CancellationToken cancelacion);

    /// <summary>El valor es el artículo del catálogo, o null si no existe (404).</summary>
    Task<RespuestaModulo<ArticuloAlmacen>> ConsultarArticuloAsync(string claveArticulo, CancellationToken cancelacion);
}
