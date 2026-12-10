using Dapper;
using Quirofano.Api.Domain.POCOS;
using Quirofano.Api.Infraestructura.Clientes;
using Quirofano.Api.Presenters.Interfaces;
using Quirofano.Api.Test.BaseDatos;

namespace Quirofano.Api.Test.Fallas;

/// <summary>
/// Banco de Sangre real (falso de las pruebas), pero al cancelar un folio que empieza con
/// <see cref="MovimientosPrueba.FolioSangreCambia"/> la cirugía empieza, con su propia conexión,
/// mientras Banco de Sangre responde. Si la cirugía siguiera bloqueada durante la llamada, ese
/// cambio esperaría y la prueba se trabaría.
/// </summary>
public sealed class BancoSangreQueCambiaLaCirugia(IHttpClientFactory fabrica, IConexiones conexiones) : IBancoSangreCliente
{
    private const string Empezar =
        "UPDATE cirugias SET estado = 'EN_CURSO' WHERE folio_banco_sangre = @folio AND estado = 'PROGRAMADA'";

    private readonly BancoSangreCliente real = new(fabrica.CreateClient(nameof(IBancoSangreCliente)));

    public Task<RespuestaModulo<string>> SolicitarSangreAsync(PedidoSangre pedido, CancellationToken cancelacion) =>
        real.SolicitarSangreAsync(pedido, cancelacion);

    public Task<RespuestaModulo<int?>> ConsultarDisponibilidadAsync(ConsultaDisponibilidad consulta, CancellationToken cancelacion) =>
        real.ConsultarDisponibilidadAsync(consulta, cancelacion);

    public Task<RespuestaModulo<bool>> AvisarTransfusionAsync(TransfusionSangre transfusion, CancellationToken cancelacion) =>
        real.AvisarTransfusionAsync(transfusion, cancelacion);

    public Task<RespuestaModulo<string>> PedirAdicionalAsync(string folioReserva, PedidoAdicionalSangre pedido, CancellationToken cancelacion) =>
        real.PedirAdicionalAsync(folioReserva, pedido, cancelacion);

    public async Task<RespuestaModulo<bool>> CancelarSolicitudAsync(string folio, CancelacionSangre cancelacion, CancellationToken token)
    {
        var respuesta = await real.CancelarSolicitudAsync(folio, cancelacion, token);
        if (folio.StartsWith(MovimientosPrueba.FolioSangreCambia, StringComparison.Ordinal))
        {
            await using var conexion = await conexiones.AbrirEscrituraAsync(token);
            await conexion.ExecuteAsync(new CommandDefinition(Empezar, new { folio }, cancellationToken: token));
        }

        return respuesta;
    }
}
