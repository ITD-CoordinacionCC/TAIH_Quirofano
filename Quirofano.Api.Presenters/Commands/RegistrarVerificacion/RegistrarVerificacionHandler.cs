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
/// Consulta a Trabajo Social, Expediente y Banco de Sangre antes de abrir la transacción, para no
/// tener bloqueada la cirugía mientras responden. Después la bloquea, vuelve a validar su estado y
/// su encargado, que pudieron cambiar durante la consulta, calcula el resultado y lo guarda en la
/// transacción: la verificación, sus puntos, el nuevo estado de la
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
        var previa = ReglasCirugiaSegura.FolioCabe(command.FolioCirugia)
            ? await verificaciones.ObtenerCirugiaAsync(conexion, null, command.FolioCirugia, cancelacion)
            : null;
        if (previa is null)
        {
            return ReglasCirugiaSegura.NoEncontrada<VerificacionResultadoResponse>(command.FolioCirugia);
        }

        var rechazo = ReglasVerificacion.ValidarCirugia(previa, command.Usuario);
        if (rechazo is not null)
        {
            return rechazo;
        }

        var consultados = await antecedentes.ConsultarAsync(previa, cancelacion);
        await using var transaccion = await conexion.BeginTransactionAsync(cancelacion);

        // Las cirugías no se borran: la que se acaba de leer sigue existiendo.
        var cirugia = (await verificaciones.ObtenerCirugiaAsync(conexion, transaccion, command.FolioCirugia, cancelacion))!;
        return ReglasVerificacion.ValidarCirugia(cirugia, command.Usuario)
            ?? await RegistrarAsync(transaccion, cirugia, consultados, command, cancelacion);
    }

    private async Task<Resultado<VerificacionResultadoResponse>> RegistrarAsync(
        DbTransaction transaccion,
        CirugiaParaVerificar cirugia,
        Antecedentes consultados,
        RegistrarVerificacionCommand command,
        CancellationToken cancelacion)
    {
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
