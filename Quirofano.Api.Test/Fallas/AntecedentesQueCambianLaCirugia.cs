using Dapper;
using Quirofano.Api.Domain.POCOS;
using Quirofano.Api.Infraestructura.services;
using Quirofano.Api.Presenters.Interfaces;
using Quirofano.Api.Test.BaseDatos;
using Quirofano.Api.Test.Helpers;

namespace Quirofano.Api.Test.Fallas;

/// <summary>
/// Consulta real a los otros módulos (falsos), pero para la cirugía
/// <see cref="VerificacionPrueba.CambiaDuranteLaConsulta"/> el jefe cambia al encargado, con su
/// propia conexión, mientras los módulos responden. Si la cirugía siguiera bloqueada durante la
/// consulta, ese cambio esperaría al registro y la prueba se trabaría.
/// </summary>
public sealed class AntecedentesQueCambianLaCirugia(AntecedentesPreoperatoriosService real, IConexiones conexiones)
    : IAntecedentesPreoperatorios
{
    private const string CambiarEncargado =
        "UPDATE cirugias SET encargado_verificacion = @encargado WHERE folio = @folio";

    public async Task<Antecedentes> ConsultarAsync(CirugiaParaVerificar cirugia, CancellationToken cancelacion)
    {
        var antecedentes = await real.ConsultarAsync(cirugia, cancelacion);
        if (cirugia.Folio == VerificacionPrueba.CambiaDuranteLaConsulta)
        {
            await using var conexion = await conexiones.AbrirEscrituraAsync(cancelacion);
            await conexion.ExecuteAsync(new CommandDefinition(
                CambiarEncargado,
                new { encargado = TokenSeguridad.Personal(CuentasPrueba.VerificacionAnestesia), folio = cirugia.Folio },
                cancellationToken: cancelacion));
        }

        return antecedentes;
    }
}
