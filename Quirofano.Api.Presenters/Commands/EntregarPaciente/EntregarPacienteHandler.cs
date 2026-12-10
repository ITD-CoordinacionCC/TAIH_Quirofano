using System.Data.Common;
using MediatR;
using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Domain.Entidades;
using Quirofano.Api.Domain.POCOS;
using Quirofano.Api.Presenters.Interfaces;
using Quirofano.Api.Presenters.Resultados;

namespace Quirofano.Api.Presenters.Commands.EntregarPaciente;

/// <summary>
/// Avisa a Piso (ENV-015) y, si lo recibe, guarda la entrega. Solo escribe en una tabla, sin
/// transacción, y no tiene bloqueada la cirugía mientras Piso responde. La claveOrigen es la
/// clave de la cirugía: si dos entregas llegan a la vez, Piso responde con el mismo ingreso y la
/// base guarda solo una (la otra responde 409).
/// </summary>
public sealed class EntregarPacienteHandler(
    IConexiones conexiones, IEntregaRepository entregas, IEquipoQuirurgicoRepository equipo, IPisoCliente piso, IHoraLocal hora)
    : IRequestHandler<EntregarPacienteCommand, Resultado<EntregaResponse>>
{
    public async Task<Resultado<EntregaResponse>> Handle(EntregarPacienteCommand command, CancellationToken cancelacion)
    {
        var invalida = ReglasEntrega.ValidarDatos(command.Datos);
        if (invalida is not null)
        {
            return invalida;
        }

        await using var conexion = await conexiones.AbrirEscrituraAsync(cancelacion);
        var cirugia = ReglasCirugiaSegura.FolioCabe(command.FolioCirugia)
            ? await entregas.ObtenerCirugiaAsync(conexion, command.FolioCirugia, cancelacion)
            : null;
        if (cirugia is null)
        {
            return ReglasCirugiaSegura.NoEncontrada<EntregaResponse>(command.FolioCirugia);
        }

        var entregadoPor = command.Datos.EntregadoPorUuid!.Value;
        var integrantes = await equipo.ConsultarAsync(conexion, null, cirugia.Id, cancelacion);
        var esCirculante = integrantes.Exists(i => i.PersonalUuid == entregadoPor && i.Rol == RolesEquipo.Circulante);
        return ReglasEntrega.ValidarCirugia(cirugia, esCirculante, entregadoPor)
            ?? await EntregarAsync(conexion, cirugia, command, cancelacion);
    }

    private async Task<Resultado<EntregaResponse>> EntregarAsync(
        DbConnection conexion, CirugiaParaEntregar cirugia, EntregarPacienteCommand command, CancellationToken cancelacion)
    {
        var ingreso = new IngresoPostoperatorio(
            cirugia,
            command.Datos.TipoAnestesia!,
            hora.Ahora(),
            command.Datos.IndicacionesPostoperatorias!.Trim(),
            command.Datos.EntregadoPorUuid!.Value);
        var respuesta = await piso.EntregarPacienteAsync(ingreso, cancelacion);
        if (!respuesta.Respondio)
        {
            return ReglasCirugiaSegura.Falla<EntregaResponse>(TipoFalla.ServicioExterno, CodigosError.PisoNoDisponible, Mensajes.PisoNoRecibio);
        }

        if (respuesta.Valor!.CodigoRechazo is { } rechazo)
        {
            return ReglasEntrega.Rechazo(rechazo, cirugia);
        }

        var entrega = new EntregaRecuperacion
        {
            CirugiaId = cirugia.Id,
            FolioIngreso = respuesta.Valor.FolioIngreso!,
            TipoAnestesia = ingreso.TipoAnestesia,
            Indicaciones = ingreso.Indicaciones,
            EntregadoPorUuid = ingreso.EntregadoPorUuid,
            HoraSalidaSala = ingreso.HoraSalidaSala,
            Responsable = command.Usuario,
        };
        return await entregas.RegistrarAsync(conexion, entrega, cancelacion)
            ? Resultado<EntregaResponse>.Exito(ReglasEntrega.ARespuesta(cirugia.Folio, cirugia.FolioReservaCama, entrega))
            : ReglasCirugiaSegura.Falla<EntregaResponse>(
                TipoFalla.Duplicado, CodigosError.PacienteYaEntregado, Mensajes.PacienteYaEntregado, cirugia.Folio);
    }
}
