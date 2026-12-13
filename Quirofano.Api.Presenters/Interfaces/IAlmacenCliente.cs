using Quirofano.Api.Domain.POCOS;

namespace Quirofano.Api.Presenters.Interfaces;

/// <summary>Almacén: solicitud de insumos (ENV-011) y consulta de su catálogo (ENV-013).</summary>
public interface IAlmacenCliente
{
    /// <summary>El valor es el id y el folio de la solicitud, nueva o ya recibida con ese borradorId.</summary>
    Task<RespuestaModulo<SolicitudRecibida>> PedirReposicionAsync(SolicitudInsumos solicitud, CancellationToken cancelacion);

    /// <summary>El valor es el artículo del catálogo, o null si no existe (404).</summary>
    Task<RespuestaModulo<ArticuloAlmacen>> ConsultarArticuloAsync(string claveArticulo, CancellationToken cancelacion);
}
