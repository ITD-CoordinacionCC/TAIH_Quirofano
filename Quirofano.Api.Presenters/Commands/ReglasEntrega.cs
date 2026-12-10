using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Domain.dtos.requests;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Domain.Entidades;
using Quirofano.Api.Domain.POCOS;
using Quirofano.Api.Presenters.Resultados;

namespace Quirofano.Api.Presenters.Commands;

/// <summary>Reglas de la entrega del paciente a Piso (QX-13).</summary>
public static class ReglasEntrega
{
    private static readonly Dictionary<string, string> MensajesRechazo = new()
    {
        [CodigosError.ReservaCamaNoEncontrada] = Mensajes.ReservaCamaNoEncontrada,
        [CodigosError.ReservaCamaRechazada] = Mensajes.ReservaCamaRechazada,
    };

    /// <summary>Tipo de anestesia del catálogo, indicaciones y quién entrega; regresa null si los datos están completos.</summary>
    public static Resultado<EntregaResponse>? ValidarDatos(EntregarPacienteRequest datos)
    {
        var errores = new List<ErrorResultado>();
        if (datos.TipoAnestesia is null || !Entrega.TiposAnestesia.Contains(datos.TipoAnestesia))
        {
            errores.Add(new ErrorResultado(CodigosError.EntregaInvalida, Mensajes.TipoAnestesiaInvalido));
        }

        if (string.IsNullOrWhiteSpace(datos.IndicacionesPostoperatorias) || datos.IndicacionesPostoperatorias.Length > Entrega.LargoIndicaciones)
        {
            errores.Add(new ErrorResultado(CodigosError.EntregaInvalida, Mensajes.IndicacionesInvalidas));
        }

        if (datos.EntregadoPorUuid is null)
        {
            errores.Add(new ErrorResultado(CodigosError.EntregaInvalida, Mensajes.EntregadoPorObligatorio));
        }

        return errores.Count == 0 ? null : Resultado<EntregaResponse>.Fallo(TipoFalla.Validacion, errores);
    }

    /// <summary>Solo se entrega una cirugía terminada (QX-07.6), por una circulante de su equipo.</summary>
    public static Resultado<EntregaResponse>? ValidarCirugia(CirugiaParaEntregar cirugia, bool esCirculante, Guid entregadoPor) =>
        (cirugia.Estado, esCirculante) switch
        {
            (not EstadosCirugia.Terminada, _) => ReglasCirugiaSegura.Falla<EntregaResponse>(
                TipoFalla.Conflicto, CodigosError.EstadoCirugiaInvalido, Mensajes.EstadoCirugiaInvalido, cirugia.Folio, cirugia.Estado),
            (_, false) => ReglasCirugiaSegura.Falla<EntregaResponse>(
                TipoFalla.Validacion, CodigosError.EntregaInvalida, Mensajes.EntregadoPorInvalido, entregadoPor, cirugia.Folio),
            _ => null,
        };

    /// <summary>Piso no tiene la reserva de cama o la rechazó: no se entrega.</summary>
    public static Resultado<EntregaResponse> Rechazo(string codigo, CirugiaParaEntregar cirugia) =>
        ReglasCirugiaSegura.Falla<EntregaResponse>(TipoFalla.Conflicto, codigo, MensajesRechazo[codigo], cirugia.Folio);

    public static EntregaResponse ARespuesta(string folio, string? folioReserva, EntregaRecuperacion entrega) => new(
        folio,
        entrega.FolioIngreso,
        folioReserva,
        entrega.TipoAnestesia,
        entrega.Indicaciones,
        entrega.EntregadoPorUuid,
        entrega.HoraSalidaSala,
        entrega.Responsable);
}
