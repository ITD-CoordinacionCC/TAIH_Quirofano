using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Domain.dtos.requests;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Domain.Entidades;
using Quirofano.Api.Domain.POCOS;
using Quirofano.Api.Presenters.Resultados;

namespace Quirofano.Api.Presenters.Commands;

/// <summary>Reglas del estudio de imagen durante la cirugía (QX-12).</summary>
public static class ReglasEstudiosImagen
{
    /// <summary>Un estudio del catálogo, las indicaciones (hasta 250 caracteres) y el cirujano que lo pide.</summary>
    public static List<ErrorResultado> Validar(PedirEstudioImagenRequest datos)
    {
        var indicaciones = datos.Indicaciones?.Trim() ?? string.Empty;
        var reglas = new List<(bool Falla, string Codigo, string Mensaje)>
        {
            (!EstudiosImagen.Catalogo.Contains(datos.Estudio ?? string.Empty), CodigosError.EstudioImagenInvalido, Mensajes.EstudioImagenInvalido),
            (indicaciones.Length is 0 or > EstudiosImagen.IndicacionesMaximas,
                CodigosError.IndicacionesEstudioInvalidas, Mensajes.IndicacionesEstudioInvalidas),
            (datos.CirujanoUuid is null || datos.CirujanoUuid == Guid.Empty, CodigosError.CirujanoInvalido, Mensajes.FaltaCirujanoEstudio),
        };
        return reglas.Where(r => r.Falla).Select(r => new ErrorResultado(r.Codigo, r.Mensaje)).ToList();
    }

    /// <summary>Se pide con la cirugía en preparación o en curso, y lo pide un cirujano de su equipo.</summary>
    public static Resultado<EstudioImagenResponse>? ValidarCirugia(CirugiaParaEstudio cirugia, bool esCirujano, Guid cirujano) =>
        (EstudiosImagen.EstadosQuePermitenPedir.Contains(cirugia.Estado), esCirujano) switch
        {
            (false, _) => ReglasCirugiaSegura.Falla<EstudioImagenResponse>(
                TipoFalla.Conflicto, CodigosError.EstadoCirugiaInvalido, Mensajes.EstadoCirugiaInvalido, cirugia.Folio, cirugia.Estado),
            (_, false) => ReglasCirugiaSegura.Falla<EstudioImagenResponse>(
                TipoFalla.Validacion, CodigosError.CirujanoInvalido, Mensajes.CirujanoEstudioInvalido, cirujano, cirugia.Folio),
            _ => null,
        };

    public static EstudioImagenResponse ARespuesta(string folio, EstudioImagen estudio) => new(
        folio, estudio.Estudio, estudio.Indicaciones, estudio.CirujanoUuid, estudio.FolioImagenologia, estudio.Responsable, estudio.SolicitadoEn);

    /// <summary>QX-12.2: Imagenología lo recibió si lo conoce, y sabe qué se le pidió si su estudio es el mismo.</summary>
    public static ConfirmacionEstudioImagenResponse Confirmacion(string folio, EstudioImagen pedido, EstadoEstudioImagen? enImagenologia) => new(
        folio,
        pedido.FolioImagenologia,
        pedido.Estudio,
        enImagenologia is not null,
        enImagenologia?.Estudio,
        enImagenologia?.Estado,
        enImagenologia?.FechaActualizacion,
        enImagenologia?.Estudio == pedido.Estudio);
}
