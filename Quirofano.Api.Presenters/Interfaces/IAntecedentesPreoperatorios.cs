using Quirofano.Api.Domain.POCOS;

namespace Quirofano.Api.Presenters.Interfaces;

/// <summary>Consulta a Trabajo Social, Expediente y Banco de Sangre para la verificación (QX-06.2 a QX-06.4).</summary>
public interface IAntecedentesPreoperatorios
{
    /// <summary>Nunca falla: un módulo que no responde queda como NO_VERIFICADO (QX-06.7).</summary>
    Task<Antecedentes> ConsultarAsync(CirugiaParaVerificar cirugia, CancellationToken cancelacion);
}
