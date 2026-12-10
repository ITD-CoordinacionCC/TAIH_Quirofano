using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Domain.POCOS;
using Quirofano.Api.Presenters.Interfaces;

namespace Quirofano.Api.Infraestructura.services;

/// <summary>
/// QX-06.2 a QX-06.4: consulta en orden a Trabajo Social, Expediente y Banco de Sangre. A Banco de
/// Sangre solo si la cirugía pide sangre, con el grupo y el Rh del resumen clínico si vienen
/// (equipo.md, "Banco de Sangre").
/// </summary>
public sealed class AntecedentesPreoperatoriosService(
    ITrabajoSocialCliente trabajoSocial, IExpedienteCliente expediente, IBancoSangreCliente bancoSangre) : IAntecedentesPreoperatorios
{
    public async Task<Antecedentes> ConsultarAsync(CirugiaParaVerificar cirugia, CancellationToken cancelacion)
    {
        var identidad = await trabajoSocial.ConsultarIdentidadAsync(cirugia.PacienteUuid, cirugia.Folio, cancelacion);
        var resumen = await expediente.ConsultarResumenAsync(cirugia.PacienteUuid, cancelacion);
        var sangre = await ConsultarSangreAsync(cirugia.ComponenteSangre, resumen.Valor, cancelacion);
        return new Antecedentes(
            new IdentidadConsultada(Estado(identidad), identidad.Valor),
            new ResumenConsultado(Estado(resumen), resumen.Valor),
            sangre);
    }

    private static string Estado<T>(RespuestaModulo<T> respuesta) => respuesta switch
    {
        { Respondio: false } => Verificacion.NoVerificado,
        { Valor: null } => Verificacion.NoEncontrado,
        _ => Verificacion.Confirmado,
    };

    private async Task<SangreConsultada> ConsultarSangreAsync(string? componente, ResumenClinico? resumen, CancellationToken cancelacion)
    {
        if (componente is null)
        {
            return new SangreConsultada(Verificacion.NoRequerido, null, null);
        }

        var disponibilidad = await bancoSangre.ConsultarDisponibilidadAsync(
            new ConsultaDisponibilidad(componente, resumen?.GrupoSanguineo, resumen?.Rh), cancelacion);
        return disponibilidad.Respondio
            ? new SangreConsultada(Verificacion.Confirmado, componente, disponibilidad.Valor)
            : new SangreConsultada(Verificacion.NoVerificado, componente, null);
    }
}
