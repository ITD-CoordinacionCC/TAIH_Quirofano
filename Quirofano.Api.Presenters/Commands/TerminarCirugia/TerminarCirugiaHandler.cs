using System.Data.Common;
using MediatR;
using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Domain.POCOS;
using Quirofano.Api.Presenters.Interfaces;
using Quirofano.Api.Presenters.Resultados;

namespace Quirofano.Api.Presenters.Commands.TerminarCirugia;

public sealed class TerminarCirugiaHandler(IConexiones conexiones, ICirugiaSeguraRepository cirugiaSegura)
    : IRequestHandler<TerminarCirugiaCommand, Resultado<CirugiaTerminadaResponse>>
{
    public async Task<Resultado<CirugiaTerminadaResponse>> Handle(TerminarCirugiaCommand command, CancellationToken cancelacion)
    {
        await using var conexion = await conexiones.AbrirEscrituraAsync(cancelacion);
        await using var transaccion = await conexion.BeginTransactionAsync(cancelacion);
        var cirugia = ReglasCirugiaSegura.FolioCabe(command.FolioCirugia)
            ? await cirugiaSegura.ObtenerCirugiaAsync(conexion, transaccion, command.FolioCirugia, cancelacion)
            : null;
        if (cirugia is null || cirugia.Estado != EstadosCirugia.EnCurso)
        {
            return cirugia is null
                ? ReglasCirugiaSegura.NoEncontrada<CirugiaTerminadaResponse>(command.FolioCirugia)
                : ReglasCirugiaSegura.EstadoInvalido<CirugiaTerminadaResponse>(cirugia);
        }

        return await TerminarAsync(transaccion, cirugia, cancelacion);
    }

    private async Task<Resultado<CirugiaTerminadaResponse>> TerminarAsync(
        DbTransaction transaccion, CirugiaEnQuirofano cirugia, CancellationToken cancelacion)
    {
        var fases = await cirugiaSegura.ConsultarFasesAsync(transaccion.Connection!, transaccion, cirugia.Id, cancelacion);
        var conteo = await cirugiaSegura.ObtenerConteoAsync(transaccion.Connection!, transaccion, cirugia.Id, cancelacion);
        if (!fases.Exists(fase => fase.Fase == CirugiaSegura.Salida))
        {
            return ReglasCirugiaSegura.Falla<CirugiaTerminadaResponse>(
                TipoFalla.Conflicto, CodigosError.SalidaPendiente, Mensajes.SalidaPendiente, cirugia.Folio);
        }

        if (conteo is not { CuentaCorrecta: true })
        {
            return ReglasCirugiaSegura.Falla<CirugiaTerminadaResponse>(
                TipoFalla.Conflicto, CodigosError.CuentaIncorrecta, Mensajes.CuentaIncorrecta, cirugia.Folio);
        }

        await cirugiaSegura.CambiarEstadoAsync(transaccion, cirugia.Id, EstadosCirugia.Terminada, cancelacion);
        await transaccion.CommitAsync(cancelacion);
        return Resultado<CirugiaTerminadaResponse>.Exito(new CirugiaTerminadaResponse(cirugia.Folio, EstadosCirugia.Terminada));
    }
}
