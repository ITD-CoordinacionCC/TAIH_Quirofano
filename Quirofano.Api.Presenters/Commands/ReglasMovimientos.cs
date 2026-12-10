using System.Globalization;
using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Domain.POCOS;
using Quirofano.Api.Presenters.Interfaces;
using Quirofano.Api.Presenters.Resultados;

namespace Quirofano.Api.Presenters.Commands;

/// <summary>Reglas para reprogramar, suspender o cancelar una cirugía (QX-04).</summary>
public static class ReglasMovimientos
{
    private const string FormatoHora = "yyyy-MM-dd HH:mm";

    /// <summary>QX-04.4: el motivo es obligatorio y sale del catálogo.</summary>
    public static ErrorResultado? ValidarMotivo(string? motivo) =>
        motivo is not null && MovimientosCirugia.Motivos.Contains(motivo)
            ? null
            : new ErrorResultado(CodigosError.MotivoInvalido, Mensajes.MotivoInvalido);

    /// <summary>La cirugía existe y su estado permite el cambio.</summary>
    public static Resultado<ProgramacionCirugiaResponse>? Validar(CirugiaProgramada? cirugia, string folio, List<string> permitidos) =>
        cirugia switch
        {
            null => ReglasCirugiaSegura.NoEncontrada<ProgramacionCirugiaResponse>(folio),
            _ when !permitidos.Contains(cirugia.Estado) => ReglasCirugiaSegura.Falla<ProgramacionCirugiaResponse>(
                TipoFalla.Conflicto, CodigosError.EstadoCirugiaInvalido, Mensajes.EstadoCirugiaInvalido, cirugia.Folio, cirugia.Estado),
            _ => null,
        };

    public static Resultado<ProgramacionCirugiaResponse> SalaOcupada(string claveSala, DateTime inicio, DateTime fin) =>
        ReglasCirugiaSegura.Falla<ProgramacionCirugiaResponse>(
            TipoFalla.Duplicado,
            CodigosError.SalaOcupada,
            Mensajes.SalaOcupada,
            claveSala,
            inicio.ToString(FormatoHora, CultureInfo.InvariantCulture),
            fin.ToString(FormatoHora, CultureInfo.InvariantCulture));

    public static Resultado<ProgramacionCirugiaResponse> BancoSangreNoLibero() =>
        ReglasCirugiaSegura.Falla<ProgramacionCirugiaResponse>(
            TipoFalla.ServicioExterno, CodigosError.BancoSangreNoDisponible, Mensajes.BancoSangreNoLibero);

    /// <summary>
    /// QX-04.2 y QX-04.3: Banco de Sangre libera lo que se pidió para la cirugía (ENV-007). La
    /// clave de la cirugía es el uidCancelacionOrigen, así que un reintento no se duplica. Sin
    /// pedido de sangre no hay nada que liberar.
    /// </summary>
    public static async Task<bool> LiberarSangreAsync(
        IBancoSangreCliente bancoSangre, CirugiaProgramada cirugia, string motivo, CancellationToken cancelacion) =>
        cirugia.FolioBancoSangre is null
        || (await bancoSangre.CancelarSolicitudAsync(cirugia.FolioBancoSangre, new CancelacionSangre(cirugia.Clave, motivo), cancelacion)).Respondio;

    public static ProgramacionCirugiaResponse ARespuesta(CirugiaProgramada cirugia) => new(
        cirugia.Folio,
        cirugia.Estado,
        cirugia.ClaveSala,
        cirugia.InicioProgramado,
        cirugia.FinProgramado,
        cirugia.MotivoCancelacion,
        cirugia.TipoMovimiento is null
            ? null
            : new MovimientoResponse(cirugia.TipoMovimiento, cirugia.MotivoMovimiento!, cirugia.FechaMovimiento!.Value));
}
