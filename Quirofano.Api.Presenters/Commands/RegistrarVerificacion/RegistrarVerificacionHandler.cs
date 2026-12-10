using System.Data.Common;
using MediatR;
using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Domain.dtos.requests;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Domain.Entidades;
using Quirofano.Api.Domain.POCOS;
using Quirofano.Api.Presenters.Interfaces;
using Quirofano.Api.Presenters.Resultados;

namespace Quirofano.Api.Presenters.Commands.RegistrarVerificacion;

/// <summary>
/// Con la cirugía bloqueada consulta a Trabajo Social, Expediente y Banco de Sangre, calcula el
/// resultado y lo guarda en una transacción: la verificación, sus puntos, el nuevo estado de la
/// cirugía y, si no es apta, la suspensión con su motivo, que el módulo de origen ve como
/// ultimoMovimiento al consultar su solicitud (QX-06.6). Una verificación no verificada también se
/// guarda y la cirugía sigue programada (QX-06.7).
/// </summary>
public sealed class RegistrarVerificacionHandler(
    IConexiones conexiones, IVerificacionRepository verificaciones, IAntecedentesPreoperatorios antecedentes, IHoraLocal hora)
    : IRequestHandler<RegistrarVerificacionCommand, Resultado<VerificacionResultadoResponse>>
{
    public async Task<Resultado<VerificacionResultadoResponse>> Handle(RegistrarVerificacionCommand command, CancellationToken cancelacion)
    {
        var incompleta = ReglasVerificacion.ValidarRespuestas(command.Respuestas);
        if (incompleta is not null)
        {
            return incompleta;
        }

        await using var conexion = await conexiones.AbrirEscrituraAsync(cancelacion);
        await using var transaccion = await conexion.BeginTransactionAsync(cancelacion);
        var cirugia = ReglasCirugiaSegura.FolioCabe(command.FolioCirugia)
            ? await verificaciones.ObtenerCirugiaAsync(conexion, transaccion, command.FolioCirugia, cancelacion)
            : null;
        return cirugia is null
            ? ReglasCirugiaSegura.NoEncontrada<VerificacionResultadoResponse>(command.FolioCirugia)
            : ReglasVerificacion.ValidarEstado<VerificacionResultadoResponse>(cirugia)
                ?? ReglasVerificacion.ValidarEncargado(cirugia, command.Usuario)
                ?? await RegistrarAsync(transaccion, cirugia, command, cancelacion);
    }

    private async Task<Resultado<VerificacionResultadoResponse>> RegistrarAsync(
        DbTransaction transaccion, CirugiaParaVerificar cirugia, RegistrarVerificacionCommand command, CancellationToken cancelacion)
    {
        var consultados = await antecedentes.ConsultarAsync(cirugia, cancelacion);
        var (resultado, motivo) = ReglasVerificacion.Calcular(consultados, command.Respuestas!);
        var verificacion = new VerificacionPreoperatoria
        {
            CirugiaId = cirugia.Id,
            Resultado = resultado,
            Motivo = motivo,
            Identidad = consultados.Identidad.Estado,
            ResumenClinico = consultados.ResumenClinico.Estado,
            Sangre = consultados.Sangre.Estado,
            SangreDisponible = consultados.Sangre.Disponibles,
            Responsable = command.Usuario,
            RegistradaEn = hora.Ahora(),
        };
        var puntos = Verificacion.Puntos.ConvertAll(punto => new PuntoVerificacion
        {
            Punto = punto,
            Cumplido = command.Respuestas!.Single(r => r.Punto == punto && r.Cumplido is not null).Cumplido!.Value,
        });
        await verificaciones.RegistrarAsync(transaccion, verificacion, puntos, cancelacion);
        var estado = ReglasVerificacion.EstadoResultante(resultado);
        await CambiarEstadoAsync(transaccion, cirugia, verificacion, estado, cancelacion);
        await transaccion.CommitAsync(cancelacion);
        return Resultado<VerificacionResultadoResponse>.Exito(new VerificacionResultadoResponse(
            ReglasVerificacion.ARespuesta(cirugia.Folio, estado, verificacion, puntos), consultados));
    }

    private async Task CambiarEstadoAsync(
        DbTransaction transaccion, CirugiaParaVerificar cirugia, VerificacionPreoperatoria verificacion, string estado,
        CancellationToken cancelacion)
    {
        if (estado == cirugia.Estado)
        {
            return;
        }

        await verificaciones.CambiarEstadoAsync(transaccion, cirugia.Id, estado, cancelacion);
        if (estado == EstadosCirugia.Suspendida)
        {
            await verificaciones.RegistrarMovimientoAsync(
                transaccion,
                new MovimientoCirugia
                {
                    CirugiaId = cirugia.Id,
                    Tipo = Verificacion.MovimientoSuspension,
                    Motivo = verificacion.Motivo!,
                    Fecha = verificacion.RegistradaEn,
                },
                cancelacion);
        }
    }
}
