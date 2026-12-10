using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Domain.dtos.requests;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Domain.Entidades;
using Quirofano.Api.Domain.POCOS;
using Quirofano.Api.Presenters.Resultados;

namespace Quirofano.Api.Presenters.Commands;

/// <summary>Reglas del consumo de la cirugía (QX-10).</summary>
public static class ReglasConsumos
{
    /// <summary>Lo que pide cada tipo, además de la circulante.</summary>
    private static readonly Dictionary<string, Func<RegistrarConsumoRequest, List<(bool Falla, string Mensaje)>>> PorTipo = new()
    {
        [Consumos.Material] = datos =>
        [
            (string.IsNullOrWhiteSpace(datos.ClaveArticulo) || datos.ClaveArticulo.Trim().Length > Consumos.ClaveArticuloMaxima, Mensajes.ClaveArticuloInvalida),
            (CantidadInvalida(datos.Cantidad), Mensajes.CantidadConsumoInvalida),
        ],
        [Consumos.Medicamento] = datos =>
        [
            (string.IsNullOrWhiteSpace(datos.Descripcion) || datos.Descripcion.Trim().Length > Consumos.DescripcionMaxima, Mensajes.DescripcionMedicamentoInvalida),
            (CantidadInvalida(datos.Cantidad), Mensajes.CantidadConsumoInvalida),
        ],
        [Consumos.Sangre] = datos =>
        [
            (string.IsNullOrWhiteSpace(datos.FolioEntrega) || datos.FolioEntrega.Trim().Length > Consumos.FolioEntregaMaximo, Mensajes.FolioEntregaInvalido),
            (datos.UnidadUid is null || datos.UnidadUid == Guid.Empty, Mensajes.UnidadUidInvalido),
            (datos.Cantidad is not (null or 1), Mensajes.CantidadSangreInvalida),
        ],
    };

    /// <summary>QX-10.1: un tipo del catálogo, sus datos y la circulante que registra.</summary>
    public static List<ErrorResultado> Validar(RegistrarConsumoRequest datos)
    {
        var reglas = PorTipo.TryGetValue(datos.Tipo ?? string.Empty, out var delTipo)
            ? delTipo(datos)
            : [(true, Mensajes.TipoConsumoInvalido)];
        reglas.Add((datos.CirculanteUuid is null || datos.CirculanteUuid == Guid.Empty, Mensajes.FaltaCirculanteConsumo));
        return reglas.Where(r => r.Falla).Select(r => new ErrorResultado(CodigosError.ConsumoInvalido, r.Mensaje)).ToList();
    }

    /// <summary>Se registra con la cirugía en curso o terminada, y lo firma una circulante de su equipo.</summary>
    public static Resultado<ConsumoResponse>? ValidarCirugia(CirugiaConPaciente cirugia, bool esCirculante, Guid circulante) =>
        (Consumos.EstadosQuePermitenRegistrar.Contains(cirugia.Estado), esCirculante) switch
        {
            (false, _) => ReglasCirugiaSegura.Falla<ConsumoResponse>(
                TipoFalla.Conflicto, CodigosError.EstadoCirugiaInvalido, Mensajes.EstadoCirugiaInvalido, cirugia.Folio, cirugia.Estado),
            (_, false) => ReglasCirugiaSegura.Falla<ConsumoResponse>(
                TipoFalla.Validacion, CodigosError.ConsumoInvalido, Mensajes.CirculanteConsumoInvalido, circulante, cirugia.Folio),
            _ => null,
        };

    public static Resultado<ConsumoResponse> UnidadYaRegistrada(Guid unidadUid) =>
        ReglasCirugiaSegura.Falla<ConsumoResponse>(TipoFalla.Duplicado, CodigosError.UnidadSangreYaRegistrada, Mensajes.UnidadSangreYaRegistrada, unidadUid);

    /// <summary>El consumo como se guarda; la cantidad de una unidad de sangre es 1.</summary>
    public static ConsumoCirugia Consumo(long cirugiaId, RegistrarConsumoRequest datos, string usuario, DateTime ahora) => new()
    {
        Clave = Guid.CreateVersion7(),
        CirugiaId = cirugiaId,
        Tipo = datos.Tipo!,
        ClaveArticulo = datos.Tipo == Consumos.Material ? datos.ClaveArticulo!.Trim() : null,
        Descripcion = datos.Tipo == Consumos.Medicamento ? datos.Descripcion!.Trim() : null,
        Cantidad = (short)(datos.Cantidad ?? 1),
        FolioEntrega = datos.Tipo == Consumos.Sangre ? datos.FolioEntrega!.Trim() : null,
        UnidadUid = datos.Tipo == Consumos.Sangre ? datos.UnidadUid : null,
        CirculanteUuid = datos.CirculanteUuid!.Value,
        Responsable = usuario,
        RegistradoEn = ahora,
    };

    public static ConsumoCirugia ConFolioAlmacen(ConsumoCirugia consumo, string? folioAlmacen) => new()
    {
        Clave = consumo.Clave,
        CirugiaId = consumo.CirugiaId,
        Tipo = consumo.Tipo,
        ClaveArticulo = consumo.ClaveArticulo,
        Descripcion = consumo.Descripcion,
        Cantidad = consumo.Cantidad,
        FolioEntrega = consumo.FolioEntrega,
        UnidadUid = consumo.UnidadUid,
        FolioAlmacen = folioAlmacen,
        CirculanteUuid = consumo.CirculanteUuid,
        Responsable = consumo.Responsable,
        RegistradoEn = consumo.RegistradoEn,
    };

    public static ConsumoResponse ARespuesta(string folio, ConsumoCirugia consumo) => new(
        folio,
        consumo.Tipo,
        consumo.ClaveArticulo,
        consumo.Descripcion,
        consumo.Cantidad,
        consumo.FolioEntrega,
        consumo.UnidadUid,
        consumo.FolioAlmacen,
        consumo.CirculanteUuid,
        consumo.Responsable,
        consumo.RegistradoEn);

    private static bool CantidadInvalida(int? cantidad) => cantidad is not (>= 1 and <= Consumos.CantidadMaxima);
}
