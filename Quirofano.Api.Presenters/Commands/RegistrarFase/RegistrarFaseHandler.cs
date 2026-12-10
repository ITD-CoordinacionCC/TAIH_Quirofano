using System.Data.Common;
using MediatR;
using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Domain.Entidades;
using Quirofano.Api.Domain.POCOS;
using Quirofano.Api.Presenters.Interfaces;
using Quirofano.Api.Presenters.Resultados;

namespace Quirofano.Api.Presenters.Commands.RegistrarFase;

/// <summary>
/// Registra la fase con la cirugía bloqueada. La pausa quirúrgica es justo antes de la incisión:
/// con ella la cirugía pasa a en curso, en la misma transacción.
/// </summary>
public sealed class RegistrarFaseHandler(IConexiones conexiones, ICirugiaSeguraRepository cirugiaSegura, IHoraLocal hora)
    : IRequestHandler<RegistrarFaseCommand, Resultado<FaseRegistradaResponse>>
{
    public async Task<Resultado<FaseRegistradaResponse>> Handle(RegistrarFaseCommand command, CancellationToken cancelacion)
    {
        var invalida = ReglasCirugiaSegura.ValidarPuntos(command.Fase, command.PuntosConfirmados);
        if (invalida is not null)
        {
            return invalida;
        }

        await using var conexion = await conexiones.AbrirEscrituraAsync(cancelacion);
        await using var transaccion = await conexion.BeginTransactionAsync(cancelacion);
        var cirugia = ReglasCirugiaSegura.FolioCabe(command.FolioCirugia)
            ? await cirugiaSegura.ObtenerCirugiaAsync(conexion, transaccion, command.FolioCirugia, cancelacion)
            : null;
        return cirugia is null
            ? ReglasCirugiaSegura.NoEncontrada<FaseRegistradaResponse>(command.FolioCirugia)
            : await RegistrarAsync(transaccion, cirugia, command, cancelacion);
    }

    private async Task<Resultado<FaseRegistradaResponse>> RegistrarAsync(
        DbTransaction transaccion, CirugiaEnQuirofano cirugia, RegistrarFaseCommand command, CancellationToken cancelacion)
    {
        var registradas = await cirugiaSegura.ConsultarFasesAsync(transaccion.Connection!, transaccion, cirugia.Id, cancelacion);
        var rechazo = ReglasCirugiaSegura.ValidarOrden(cirugia, command.Fase, registradas);
        if (rechazo is not null)
        {
            return rechazo;
        }

        var fase = new FaseCirugiaSegura
        {
            CirugiaId = cirugia.Id,
            Fase = command.Fase,
            Responsable = command.Responsable,
            RegistradaEn = hora.Ahora(),
        };
        await cirugiaSegura.RegistrarFaseAsync(transaccion, fase, cancelacion);
        var estado = command.Fase == CirugiaSegura.PausaQuirurgica ? EstadosCirugia.EnCurso : cirugia.Estado;
        if (estado != cirugia.Estado)
        {
            await cirugiaSegura.CambiarEstadoAsync(transaccion, cirugia.Id, estado, cancelacion);
        }

        await transaccion.CommitAsync(cancelacion);
        return Resultado<FaseRegistradaResponse>.Exito(
            new FaseRegistradaResponse(cirugia.Folio, fase.Fase, fase.Responsable, fase.RegistradaEn, estado));
    }
}
