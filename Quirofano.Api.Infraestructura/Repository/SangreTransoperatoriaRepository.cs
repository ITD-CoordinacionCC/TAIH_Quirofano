using System.Data.Common;
using Dapper;
using Quirofano.Api.Domain.Entidades;
using Quirofano.Api.Domain.POCOS;
using Quirofano.Api.Presenters.Interfaces;

namespace Quirofano.Api.Infraestructura.Repository;

public sealed class SangreTransoperatoriaRepository : Repository<PedidoSangreAdicional>, ISangreTransoperatoriaRepository
{
    private static readonly string ConsultaCirugia =
        $"""
        SELECT {Cirugia.ColumnaId.Nombre} AS {nameof(CirugiaConReserva.Id)},
               {Cirugia.ColumnaFolio.Nombre} AS {nameof(CirugiaConReserva.Folio)},
               {Cirugia.ColumnaEstado.Nombre} AS {nameof(CirugiaConReserva.Estado)},
               {Cirugia.ColumnaFolioBancoSangre.Nombre} AS {nameof(CirugiaConReserva.FolioBancoSangre)}
        FROM {Cirugia.Tabla}
        WHERE {Cirugia.ColumnaFolio.Nombre} = @{Cirugia.ColumnaFolio.Nombre}
        """;

    private static readonly string ConsultaPedidos =
        $"""
        SELECT {PedidoSangreAdicional.ColumnaClave.Nombre} AS {nameof(PedidoSangreAdicional.Clave)},
               {PedidoSangreAdicional.ColumnaComponente.Nombre} AS {nameof(PedidoSangreAdicional.Componente)},
               {PedidoSangreAdicional.ColumnaUnidades.Nombre} AS {nameof(PedidoSangreAdicional.Unidades)},
               {PedidoSangreAdicional.ColumnaFolioBancoSangre.Nombre} AS {nameof(PedidoSangreAdicional.FolioBancoSangre)},
               {PedidoSangreAdicional.ColumnaResponsable.Nombre} AS {nameof(PedidoSangreAdicional.Responsable)},
               {PedidoSangreAdicional.ColumnaSolicitadoEn.Nombre} AS {nameof(PedidoSangreAdicional.SolicitadoEn)}
        FROM {PedidoSangreAdicional.Tabla}
        WHERE {PedidoSangreAdicional.ColumnaCirugiaId.Nombre} = @{PedidoSangreAdicional.ColumnaCirugiaId.Nombre}
        ORDER BY {PedidoSangreAdicional.ColumnaId.Nombre}
        """;

    private static readonly string Insertar =
        $"""
        INSERT INTO {PedidoSangreAdicional.Tabla} ({PedidoSangreAdicional.ColumnaClave.Nombre}, {PedidoSangreAdicional.ColumnaCirugiaId.Nombre},
            {PedidoSangreAdicional.ColumnaComponente.Nombre}, {PedidoSangreAdicional.ColumnaUnidades.Nombre},
            {PedidoSangreAdicional.ColumnaFolioBancoSangre.Nombre}, {PedidoSangreAdicional.ColumnaResponsable.Nombre},
            {PedidoSangreAdicional.ColumnaSolicitadoEn.Nombre})
        VALUES (@{PedidoSangreAdicional.ColumnaClave.Nombre}, @{PedidoSangreAdicional.ColumnaCirugiaId.Nombre},
            @{PedidoSangreAdicional.ColumnaComponente.Nombre}, @{PedidoSangreAdicional.ColumnaUnidades.Nombre},
            @{PedidoSangreAdicional.ColumnaFolioBancoSangre.Nombre}, @{PedidoSangreAdicional.ColumnaResponsable.Nombre},
            @{PedidoSangreAdicional.ColumnaSolicitadoEn.Nombre})
        """;

    public async Task<CirugiaConReserva?> ObtenerCirugiaAsync(DbConnection conexion, string folio, CancellationToken cancelacion)
    {
        var parametros = new DynamicParameters();
        AgregarParametro(parametros, Cirugia.ColumnaFolio, folio);
        return await conexion.QuerySingleOrDefaultAsync<CirugiaConReserva>(new CommandDefinition(ConsultaCirugia, parametros, cancellationToken: cancelacion));
    }

    public async Task<List<PedidoSangreAdicional>> ConsultarPedidosAsync(DbConnection conexion, long cirugiaId, CancellationToken cancelacion)
    {
        var parametros = new DynamicParameters();
        AgregarParametro(parametros, PedidoSangreAdicional.ColumnaCirugiaId, cirugiaId);
        var pedidos = await conexion.QueryAsync<PedidoSangreAdicional>(new CommandDefinition(ConsultaPedidos, parametros, cancellationToken: cancelacion));
        return pedidos.ToList();
    }

    public async Task InsertarAsync(DbConnection conexion, PedidoSangreAdicional pedido, CancellationToken cancelacion)
    {
        var parametros = new DynamicParameters();
        AgregarParametro(parametros, PedidoSangreAdicional.ColumnaClave, pedido.Clave);
        AgregarParametro(parametros, PedidoSangreAdicional.ColumnaCirugiaId, pedido.CirugiaId);
        AgregarParametro(parametros, PedidoSangreAdicional.ColumnaComponente, pedido.Componente);
        AgregarParametro(parametros, PedidoSangreAdicional.ColumnaUnidades, pedido.Unidades);
        AgregarParametro(parametros, PedidoSangreAdicional.ColumnaFolioBancoSangre, pedido.FolioBancoSangre);
        AgregarParametro(parametros, PedidoSangreAdicional.ColumnaResponsable, pedido.Responsable);
        AgregarParametro(parametros, PedidoSangreAdicional.ColumnaSolicitadoEn, pedido.SolicitadoEn);
        await conexion.ExecuteAsync(new CommandDefinition(Insertar, parametros, cancellationToken: cancelacion));
    }
}
