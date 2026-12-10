using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Domain.dtos.requests;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Domain.Entidades;
using Quirofano.Api.Domain.POCOS;
using Quirofano.Api.Presenters.Resultados;

namespace Quirofano.Api.Presenters.Commands;

/// <summary>Reglas del pedido urgente de sangre durante la cirugía (QX-11).</summary>
public static class ReglasSangre
{
    /// <summary>QX-11.2: un componente del catálogo y de 1 a 20 unidades.</summary>
    public static List<ErrorResultado> Validar(PedirSangreRequest datos)
    {
        var reglas = new List<(bool Falla, string Codigo, string Mensaje)>
        {
            (datos.Componente is null || !Solicitudes.ComponentesSangre.Contains(datos.Componente),
                CodigosError.ComponenteSangreInvalido, Mensajes.ComponenteSangreInvalido),
            (datos.Unidades is not (>= 1 and <= Solicitudes.UnidadesMaximas), CodigosError.UnidadesSangreInvalidas, Mensajes.UnidadesPedidoInvalidas),
        };
        return reglas.Where(r => r.Falla).Select(r => new ErrorResultado(r.Codigo, r.Mensaje)).ToList();
    }

    /// <summary>La cirugía existe, está en preparación o en curso, y tiene reserva de sangre a la cual agregar el pedido.</summary>
    public static Resultado<PedidoSangreResponse>? ValidarCirugia(CirugiaConReserva? cirugia, string folio) =>
        cirugia switch
        {
            null => ReglasCirugiaSegura.NoEncontrada<PedidoSangreResponse>(folio),
            _ when !SangreTransoperatoria.EstadosQuePermitenPedir.Contains(cirugia.Estado) => ReglasCirugiaSegura.Falla<PedidoSangreResponse>(
                TipoFalla.Conflicto, CodigosError.EstadoCirugiaInvalido, Mensajes.EstadoCirugiaInvalido, cirugia.Folio, cirugia.Estado),
            { FolioBancoSangre: null } => ReglasCirugiaSegura.Falla<PedidoSangreResponse>(
                TipoFalla.Conflicto, CodigosError.SangreSinReserva, Mensajes.SangreSinReserva, cirugia.Folio),
            _ => null,
        };

    public static PedidoSangreResponse ARespuesta(string folio, PedidoSangreAdicional pedido) =>
        new(folio, pedido.Componente, pedido.Unidades, pedido.FolioBancoSangre, pedido.Responsable, pedido.SolicitadoEn);
}
