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
    /// <summary>QX-18.2: quien pide, de 1 a 50 artículos distintos con clave y una cantidad mayor a 0.</summary>
    public static List<ErrorResultado> Validar(RegistrarRequisicionRequest datos)
    {
        var articulos = datos.Articulos ?? [];
        var reglas = new List<(bool Falla, string Mensaje)>
        {
            (datos.SolicitanteUuid is null || datos.SolicitanteUuid == Guid.Empty, Mensajes.FaltaSolicitanteRequisicion),
            (articulos.Count is 0 or > Requisiciones.ArticulosMaximos, Mensajes.RequisicionSinArticulos),
            (articulos.Exists(a => a is null || TextoInvalido(a.ClaveArticulo, Requisiciones.ClaveArticuloMaxima)),
                Mensajes.ArticuloRequisicionInvalido),
            (articulos.Exists(a => a?.Cantidad is not (> 0 and <= Requisiciones.CantidadMaxima)), Mensajes.CantidadRequisicionInvalida),
            (articulos.Where(a => a?.ClaveArticulo is not null).GroupBy(a => a.ClaveArticulo!.Trim()).Any(g => g.Count() > 1), Mensajes.ArticuloRequisicionRepetido),
        };
        return reglas.Where(r => r.Falla).Select(r => new ErrorResultado(CodigosError.RequisicionInvalida, r.Mensaje)).ToList();
    }

    /// <summary>Si es el mismo pedido: los mismos artículos con las mismas cantidades, en cualquier orden.</summary>
    public static bool EsElMismo(RequisicionAlmacen pendiente, RegistrarRequisicionRequest datos) =>
        pendiente.Articulos.Count == datos.Articulos!.Count
        && datos.Articulos.TrueForAll(a =>
            pendiente.Articulos.Exists(p => p.ClaveArticulo == a.ClaveArticulo!.Trim() && p.Cantidad == a.Cantidad));

    /// <summary>Un pedido nuevo, con su borradorId.</summary>
    public static RequisicionAlmacen Borrador(RegistrarRequisicionRequest datos, string usuario, DateTime ahora) => new()
    {
        Clave = Guid.CreateVersion7(),
        BorradorId = Guid.CreateVersion7(),
        SolicitanteUuid = datos.SolicitanteUuid!.Value,
        Responsable = usuario,
        RegistradaEn = ahora,
        Articulos = datos.Articulos!.ConvertAll(a => new ArticuloRequisicion
        {
            ClaveArticulo = a.ClaveArticulo!.Trim(),
            Cantidad = a.Cantidad!.Value,
        }),
    };

    /// <summary>Del pedido guardado sale siempre el mismo cuerpo.</summary>
    public static SolicitudInsumos Solicitud(RequisicionAlmacen requisicion) => new(
        requisicion.BorradorId,
        requisicion.Articulos.ConvertAll(a => new PartidaInsumo(a.ClaveArticulo, a.Cantidad)));

    public static RequisicionResponse ARespuesta(RequisicionAlmacen requisicion, string folioAlmacen) => new(
        requisicion.Clave,
        folioAlmacen,
        requisicion.SolicitanteUuid,
        requisicion.Responsable,
        requisicion.RegistradaEn,
        requisicion.Articulos.ConvertAll(a => new ArticuloRequisicionResponse(a.ClaveArticulo, a.Cantidad)));

    private static bool TextoInvalido(string? texto, int maximo) => string.IsNullOrWhiteSpace(texto) || texto.Trim().Length > maximo;
}
