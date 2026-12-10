using System.Data.Common;
using MediatR;
using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Domain.Entidades;
using Quirofano.Api.Domain.POCOS;
using Quirofano.Api.Presenters.Interfaces;
using Quirofano.Api.Presenters.Resultados;

namespace Quirofano.Api.Presenters.Commands.RegistrarAnestesia;

/// <summary>
/// Envía la nota anestésica a Expediente (ENV-002) antes de abrir la transacción, para no tener
/// la conexión ocupada mientras responde, y si la recibe guarda en una transacción el registro con
/// sus medicamentos y eventos. Expediente detecta repetidos por folioReferencia, así que un segundo
/// registro no crea otra nota; aquí la restricción única de la cirugía lo rechaza (QX-08.3).
/// </summary>
public sealed class RegistrarAnestesiaHandler(
    IConexiones conexiones, IAnestesiaRepository anestesias, IEquipoQuirurgicoRepository equipo, IExpedienteCliente expediente, IHoraLocal hora)
    : IRequestHandler<RegistrarAnestesiaCommand, Resultado<RegistroAnestesicoResponse>>
{
    public async Task<Resultado<RegistroAnestesicoResponse>> Handle(RegistrarAnestesiaCommand command, CancellationToken cancelacion)
    {
        var invalida = ReglasAnestesia.ValidarDatos(command.Datos);
        if (invalida is not null)
        {
            return invalida;
        }

        await using var conexion = await conexiones.AbrirEscrituraAsync(cancelacion);
        var cirugia = ReglasCirugiaSegura.FolioCabe(command.FolioCirugia)
            ? await anestesias.ObtenerCirugiaAsync(conexion, command.FolioCirugia, cancelacion)
            : null;
        if (cirugia is null)
        {
            return ReglasCirugiaSegura.NoEncontrada<RegistroAnestesicoResponse>(command.FolioCirugia);
        }

        var anestesiologo = command.Datos.AnestesiologoUuid!.Value;
        var integrantes = await equipo.ConsultarAsync(conexion, null, cirugia.Id, cancelacion);
        var esAnestesiologo = integrantes.Exists(i => i.PersonalUuid == anestesiologo && i.Rol == RolesEquipo.Anestesiologo);
        return ReglasAnestesia.ValidarCirugia(cirugia, esAnestesiologo, anestesiologo)
            ?? await RegistrarAsync(conexion, cirugia, command, cancelacion);
    }

    private async Task<Resultado<RegistroAnestesicoResponse>> RegistrarAsync(
        DbConnection conexion, CirugiaConPaciente cirugia, RegistrarAnestesiaCommand command, CancellationToken cancelacion)
    {
        var datos = command.Datos;
        var medicamentos = (datos.Medicamentos ?? []).ConvertAll(m => new MedicamentoAnestesia
        {
            Nombre = m.Nombre!.Trim(), Dosis = m.Dosis!.Trim(), Via = m.Via!.Trim(),
        });
        var eventos = (datos.Eventos ?? []).OrderBy(e => e.Hora)
            .Select(e => new EventoAnestesia { Hora = e.Hora!.Value, Descripcion = e.Descripcion!.Trim() })
            .ToList();
        var registradaEn = hora.Ahora();
        var nota = await expediente.RegistrarDocumentoAsync(
            new DocumentoClinico(
                Anestesia.TipoDocumento,
                cirugia.Folio + Anestesia.SufijoFolio,
                cirugia.PacienteUuid,
                datos.AnestesiologoUuid!.Value,
                registradaEn,
                new NotaAnestesica(
                    datos.TipoAnestesia!,
                    datos.ClasificacionAsa!.Value,
                    datos.HoraInicio!.Value,
                    datos.HoraFin,
                    medicamentos.ConvertAll(m => new MedicamentoNota(m.Nombre, m.Dosis, m.Via)),
                    eventos.ConvertAll(e => new EventoNota(e.Hora, e.Descripcion)))),
            cancelacion);
        if (!nota.Respondio)
        {
            return ReglasCirugiaSegura.Falla<RegistroAnestesicoResponse>(
                TipoFalla.ServicioExterno, CodigosError.ExpedienteNoDisponible, Mensajes.ExpedienteNoRecibio);
        }

        var anestesia = new RegistroAnestesico
        {
            CirugiaId = cirugia.Id,
            TipoAnestesia = datos.TipoAnestesia!,
            ClasificacionAsa = (short)datos.ClasificacionAsa!.Value,
            HoraInicio = datos.HoraInicio!.Value,
            HoraFin = datos.HoraFin,
            AnestesiologoUuid = datos.AnestesiologoUuid!.Value,
            FolioDocumento = nota.Valor!,
            Responsable = command.Usuario,
            RegistradaEn = registradaEn,
        };
        await using var transaccion = await conexion.BeginTransactionAsync(cancelacion);
        var id = await anestesias.InsertarAsync(transaccion, anestesia, cancelacion);
        if (id is null)
        {
            return ReglasCirugiaSegura.Falla<RegistroAnestesicoResponse>(
                TipoFalla.Duplicado, CodigosError.AnestesiaYaRegistrada, Mensajes.AnestesiaYaRegistrada, cirugia.Folio);
        }

        await anestesias.InsertarMedicamentosAsync(transaccion, id.Value, medicamentos, cancelacion);
        await anestesias.InsertarEventosAsync(transaccion, id.Value, eventos, cancelacion);
        await transaccion.CommitAsync(cancelacion);
        return Resultado<RegistroAnestesicoResponse>.Exito(ReglasAnestesia.ARespuesta(cirugia.Folio, anestesia, medicamentos, eventos));
    }
}
