using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Domain.dtos.requests;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Domain.Entidades;
using Quirofano.Api.Domain.POCOS;
using Quirofano.Api.Presenters.Resultados;

namespace Quirofano.Api.Presenters.Commands;

/// <summary>Reglas del pedido de reposición a Almacén (QX-18).</summary>
public static class ReglasRequisicion
{
    /// <summary>QX-18.2: quien pide, de 1 a 50 artículos distintos con clave, unidad y una cantidad mayor a 0.</summary>
    public static List<ErrorResultado> Validar(RegistrarRequisicionRequest datos)
    {
        var articulos = datos.Articulos ?? [];
        var reglas = new List<(bool Falla, string Mensaje)>
        {
            (datos.SolicitanteUuid is null || datos.SolicitanteUuid == Guid.Empty, Mensajes.FaltaSolicitanteRequisicion),
            (articulos.Count is 0 or > Requisiciones.ArticulosMaximos, Mensajes.RequisicionSinArticulos),
            (articulos.Exists(a => a is null || TextoInvalido(a.ClaveArticulo, Requisiciones.ClaveArticuloMaxima)
                || TextoInvalido(a.Unidad, Requisiciones.UnidadMaxima)), Mensajes.ArticuloRequisicionInvalido),
            (articulos.Exists(a => a?.Cantidad is not (> 0 and <= Requisiciones.CantidadMaxima)), Mensajes.CantidadRequisicionInvalida),
            (articulos.Where(a => a?.ClaveArticulo is not null).GroupBy(a => a.ClaveArticulo!.Trim()).Any(g => g.Count() > 1), Mensajes.ArticuloRequisicionRepetido),
        };
        return reglas.Where(r => r.Falla).Select(r => new ErrorResultado(CodigosError.RequisicionInvalida, r.Mensaje)).ToList();
    }

    public static RequisicionParaAlmacen ParaAlmacen(Guid claveOrigen, RegistrarRequisicionRequest datos) => new(
        claveOrigen,
        datos.SolicitanteUuid!.Value,
        datos.Articulos!.ConvertAll(a => new ArticuloParaAlmacen(a.ClaveArticulo!.Trim(), a.Cantidad!.Value, a.Unidad!.Trim())));

    /// <summary>Si Almacén no respondió, 503; si un artículo no existe, 404; si lo recibió, nada.</summary>
    public static Resultado<RequisicionResponse>? ValidarRespuesta(RespuestaModulo<RequisicionRecibida> respuesta) =>
        (respuesta.Respondio, respuesta.Valor) switch
        {
            (false, _) => ReglasCirugiaSegura.Falla<RequisicionResponse>(
                TipoFalla.ServicioExterno, CodigosError.AlmacenNoDisponible, Mensajes.AlmacenNoRecibioRequisicion),
            (_, null) => ReglasCirugiaSegura.Falla<RequisicionResponse>(
                TipoFalla.NoEncontrado, CodigosError.ArticuloNoEncontrado, Mensajes.ArticuloRequisicionNoEncontrado),
            _ => null,
        };

    public static RequisicionAlmacen Requisicion(
        RequisicionParaAlmacen enviada, RequisicionRecibida recibida, string usuario, DateTime ahora) => new()
    {
        Clave = enviada.ClaveOrigen,
        SolicitanteUuid = enviada.SolicitanteUuid,
        FolioAlmacen = recibida.FolioRequisicion,
        EstadoAlmacen = recibida.Estado,
        Responsable = usuario,
        RegistradaEn = ahora,
        Articulos = enviada.Articulos.ConvertAll(a => new ArticuloRequisicion
        {
            ClaveArticulo = a.ClaveArticulo,
            Cantidad = a.Cantidad,
            Unidad = a.Unidad,
        }),
    };

    public static RequisicionResponse ARespuesta(RequisicionAlmacen requisicion) => new(
        requisicion.Clave,
        requisicion.FolioAlmacen,
        requisicion.EstadoAlmacen,
        requisicion.SolicitanteUuid,
        requisicion.Responsable,
        requisicion.RegistradaEn,
        requisicion.Articulos.ConvertAll(a => new ArticuloRequisicionResponse(a.ClaveArticulo, a.Cantidad, a.Unidad)));

    private static bool TextoInvalido(string? texto, int maximo) => string.IsNullOrWhiteSpace(texto) || texto.Trim().Length > maximo;
}
