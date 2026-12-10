using System.Data.Common;
using MediatR;
using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Domain.Entidades;
using Quirofano.Api.Domain.POCOS;
using Quirofano.Api.Presenters.Interfaces;
using Quirofano.Api.Presenters.Resultados;

namespace Quirofano.Api.Presenters.Commands.RegistrarNota;

/// <summary>
/// Envía la nota postoperatoria a Expediente (ENV-002) antes de abrir la transacción y, si la
/// recibe, guarda en una transacción la nota con sus piezas. Las cuentas de gasas e instrumental
/// salen del conteo de cirugía segura. Expediente detecta repetidos por folioReferencia, así que
/// una segunda nota no crea otra; aquí la restricción única de la cirugía la rechaza (QX-09.3).
/// </summary>
public sealed class RegistrarNotaHandler(
    IConexiones conexiones,
    INotaPostoperatoriaRepository notas,
    IEquipoQuirurgicoRepository equipo,
    ICirugiaSeguraRepository cirugiaSegura,
    IExpedienteCliente expediente,
    IHoraLocal hora)
    : IRequestHandler<RegistrarNotaCommand, Resultado<NotaPostoperatoriaResponse>>
{
    public async Task<Resultado<NotaPostoperatoriaResponse>> Handle(RegistrarNotaCommand command, CancellationToken cancelacion)
    {
        var incompleta = ReglasNota.Validar(command.Datos);
        if (incompleta is not null)
        {
            return incompleta;
        }

        await using var conexion = await conexiones.AbrirEscrituraAsync(cancelacion);
        var cirugia = ReglasCirugiaSegura.FolioCabe(command.FolioCirugia)
            ? await notas.ObtenerCirugiaAsync(conexion, command.FolioCirugia, cancelacion)
            : null;
        if (cirugia is null)
        {
            return ReglasCirugiaSegura.NoEncontrada<NotaPostoperatoriaResponse>(command.FolioCirugia);
        }

        var cirujano = command.Datos.CirujanoUuid!.Value;
        var integrantes = await equipo.ConsultarAsync(conexion, null, cirugia.Id, cancelacion);
        var esCirujano = integrantes.Exists(i => i.PersonalUuid == cirujano && i.Rol == RolesEquipo.Cirujano);
        return ReglasNota.ValidarCirugia(cirugia, esCirujano, cirujano)
            ?? await RegistrarAsync(conexion, cirugia, command, cancelacion);
    }

    private async Task<Resultado<NotaPostoperatoriaResponse>> RegistrarAsync(
        DbConnection conexion, CirugiaConPaciente cirugia, RegistrarNotaCommand command, CancellationToken cancelacion)
    {
        // Una cirugía terminada siempre tiene su conteo correcto: terminarla lo exige (QX-07.6).
        var conteo = (await cirugiaSegura.ObtenerConteoAsync(conexion, null, cirugia.Id, cancelacion))!;
        var datos = command.Datos;
        var piezas = (datos.PiezasPatologia ?? []).ConvertAll(p => new PiezaPatologia { Descripcion = p!.Trim() });
        var nota = new NotaPostoperatoriaRegistrada
        {
            CirugiaId = cirugia.Id,
            ProcedimientoRealizado = datos.ProcedimientoRealizado!.Trim(),
            Hallazgos = datos.Hallazgos!.Trim(),
            SangradoMl = datos.SangradoMl!.Value,
            Complicaciones = datos.Complicaciones!.Trim(),
            CirujanoUuid = datos.CirujanoUuid!.Value,
            Responsable = command.Usuario,
            RegistradaEn = hora.Ahora(),
        };
        var folioDocumento = await expediente.RegistrarDocumentoAsync(Documento(cirugia, ReglasNota.ARespuesta(cirugia.Folio, nota, piezas, conteo)), cancelacion);
        if (!folioDocumento.Respondio)
        {
            return ReglasCirugiaSegura.Falla<NotaPostoperatoriaResponse>(
                TipoFalla.ServicioExterno, CodigosError.ExpedienteNoDisponible, Mensajes.ExpedienteNoRecibioNota);
        }

        var registrada = Con(nota, folioDocumento.Valor!);
        await using var transaccion = await conexion.BeginTransactionAsync(cancelacion);
        var id = await notas.InsertarAsync(transaccion, registrada, cancelacion);
        if (id is null)
        {
            return ReglasCirugiaSegura.Falla<NotaPostoperatoriaResponse>(
                TipoFalla.Duplicado, CodigosError.NotaYaRegistrada, Mensajes.NotaYaRegistrada, cirugia.Folio);
        }

        await notas.InsertarPiezasAsync(transaccion, id.Value, piezas, cancelacion);
        await transaccion.CommitAsync(cancelacion);
        return Resultado<NotaPostoperatoriaResponse>.Exito(ReglasNota.ARespuesta(cirugia.Folio, registrada, piezas, conteo));
    }

    /// <summary>El diagnóstico es el de la solicitud, como principal y presuntivo (ENV-002).</summary>
    private static DocumentoClinico Documento(CirugiaConPaciente cirugia, NotaPostoperatoriaResponse nota) => new(
        NotaPostoperatoria.TipoDocumento,
        cirugia.Folio + NotaPostoperatoria.SufijoFolio,
        cirugia.PacienteUuid,
        nota.CirujanoUuid,
        nota.RegistradaEn,
        new NotaPostoperatoriaContenido(
            nota.ProcedimientoRealizado,
            nota.Hallazgos,
            nota.SangradoMl,
            nota.Complicaciones,
            nota.PiezasPatologia,
            nota.CuentaGasasCorrecta,
            nota.CuentaInstrumentalCorrecta,
            [new DiagnosticoNota(cirugia.Cie10, cirugia.Diagnostico, NotaPostoperatoria.TipoDiagnostico, NotaPostoperatoria.CertezaDiagnostico)]));

    private static NotaPostoperatoriaRegistrada Con(NotaPostoperatoriaRegistrada nota, string folioDocumento) => new()
    {
        CirugiaId = nota.CirugiaId,
        ProcedimientoRealizado = nota.ProcedimientoRealizado,
        Hallazgos = nota.Hallazgos,
        SangradoMl = nota.SangradoMl,
        Complicaciones = nota.Complicaciones,
        CirujanoUuid = nota.CirujanoUuid,
        FolioDocumento = folioDocumento,
        Responsable = nota.Responsable,
        RegistradaEn = nota.RegistradaEn,
    };
}
