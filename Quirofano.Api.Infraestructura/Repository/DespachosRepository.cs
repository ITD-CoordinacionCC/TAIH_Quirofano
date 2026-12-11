using System.Data.Common;
using Dapper;
using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Domain.Entidades;
using Quirofano.Api.Domain.POCOS;
using Quirofano.Api.Presenters.Interfaces;

namespace Quirofano.Api.Infraestructura.Repository;

public sealed class DespachosRepository : Repository<DespachoFarmacia>, IDespachosRepository
{
    private static readonly string ConsultaCirugia =
        $"""
        SELECT c.{Cirugia.ColumnaId.Nombre} AS {nameof(CirugiaParaDespacho.Id)},
               c.{Cirugia.ColumnaFolio.Nombre} AS {nameof(CirugiaParaDespacho.Folio)},
               c.{Cirugia.ColumnaEstado.Nombre} AS {nameof(CirugiaParaDespacho.Estado)},
               so.{SolicitudCirugia.ColumnaPacienteUuid.Nombre} AS {nameof(CirugiaParaDespacho.PacienteUuid)},
               sa.{Sala.ColumnaClaveSala.Nombre} AS {nameof(CirugiaParaDespacho.ClaveSala)},
               COALESCE((
                   SELECT v.{VerificacionPreoperatoria.ColumnaResumenClinico.Nombre} = '{Verificacion.Confirmado}'
                          AND EXISTS (
                              SELECT 1 FROM {PuntoVerificacion.Tabla} p
                              WHERE p.{PuntoVerificacion.ColumnaVerificacionId.Nombre} = v.{VerificacionPreoperatoria.ColumnaId.Nombre}
                                AND p.{PuntoVerificacion.ColumnaPunto.Nombre} = '{DespachosFarmacia.PuntoAlergias}'
                                AND p.{PuntoVerificacion.ColumnaCumplido.Nombre})
                   FROM {VerificacionPreoperatoria.Tabla} v
                   WHERE v.{VerificacionPreoperatoria.ColumnaCirugiaId.Nombre} = c.{Cirugia.ColumnaId.Nombre}
                   ORDER BY v.{VerificacionPreoperatoria.ColumnaId.Nombre} DESC
                   LIMIT 1), false) AS {nameof(CirugiaParaDespacho.AlergiasValidadas)}
        FROM {Cirugia.Tabla} c
        JOIN {SolicitudCirugia.Tabla} so ON so.{SolicitudCirugia.ColumnaId.Nombre} = c.{Cirugia.ColumnaSolicitudId.Nombre}
        JOIN {Sala.Tabla} sa ON sa.{Sala.ColumnaId.Nombre} = c.{Cirugia.ColumnaSalaId.Nombre}
        WHERE c.{Cirugia.ColumnaFolio.Nombre} = @{Cirugia.ColumnaFolio.Nombre}
        """;

    private static readonly string SiguienteNumero = $"SELECT nextval('{DespachoFarmacia.SecuenciaFolio}')";

    private static readonly string Insertar =
        $"""
        INSERT INTO {DespachoFarmacia.Tabla} ({DespachoFarmacia.ColumnaClave.Nombre}, {DespachoFarmacia.ColumnaCirugiaId.Nombre},
            {DespachoFarmacia.ColumnaFolioReferencia.Nombre}, {DespachoFarmacia.ColumnaFolioDespacho.Nombre},
            {DespachoFarmacia.ColumnaEstadoFarmacia.Nombre}, {DespachoFarmacia.ColumnaAnestesiologoUuid.Nombre},
            {DespachoFarmacia.ColumnaAlergiasValidadas.Nombre}, {DespachoFarmacia.ColumnaResponsable.Nombre},
            {DespachoFarmacia.ColumnaSolicitadoEn.Nombre})
        VALUES (@{DespachoFarmacia.ColumnaClave.Nombre}, @{DespachoFarmacia.ColumnaCirugiaId.Nombre},
            @{DespachoFarmacia.ColumnaFolioReferencia.Nombre}, @{DespachoFarmacia.ColumnaFolioDespacho.Nombre},
            @{DespachoFarmacia.ColumnaEstadoFarmacia.Nombre}, @{DespachoFarmacia.ColumnaAnestesiologoUuid.Nombre},
            @{DespachoFarmacia.ColumnaAlergiasValidadas.Nombre}, @{DespachoFarmacia.ColumnaResponsable.Nombre},
            @{DespachoFarmacia.ColumnaSolicitadoEn.Nombre})
        RETURNING {DespachoFarmacia.ColumnaId.Nombre}
        """;

    private static readonly string InsertarMedicamento =
        $"""
        INSERT INTO {MedicamentoDespacho.Tabla} ({MedicamentoDespacho.ColumnaDespachoId.Nombre}, {MedicamentoDespacho.ColumnaClaveMedicamento.Nombre},
            {MedicamentoDespacho.ColumnaDosis.Nombre}, {MedicamentoDespacho.ColumnaVia.Nombre}, {MedicamentoDespacho.ColumnaCantidad.Nombre})
        VALUES (@{MedicamentoDespacho.ColumnaDespachoId.Nombre}, @{MedicamentoDespacho.ColumnaClaveMedicamento.Nombre},
            @{MedicamentoDespacho.ColumnaDosis.Nombre}, @{MedicamentoDespacho.ColumnaVia.Nombre}, @{MedicamentoDespacho.ColumnaCantidad.Nombre})
        """;

    public async Task<CirugiaParaDespacho?> ObtenerCirugiaAsync(DbConnection conexion, string folio, CancellationToken cancelacion)
    {
        var parametros = new DynamicParameters();
        AgregarParametro(parametros, Cirugia.ColumnaFolio, folio);
        return await conexion.QuerySingleOrDefaultAsync<CirugiaParaDespacho>(
            new CommandDefinition(ConsultaCirugia, parametros, cancellationToken: cancelacion));
    }

    public async Task<long> SiguienteNumeroAsync(DbConnection conexion, CancellationToken cancelacion) =>
        await conexion.ExecuteScalarAsync<long>(new CommandDefinition(SiguienteNumero, cancellationToken: cancelacion));

    public async Task<long> InsertarAsync(DbTransaction transaccion, DespachoFarmacia despacho, CancellationToken cancelacion)
    {
        var parametros = new DynamicParameters();
        AgregarParametro(parametros, DespachoFarmacia.ColumnaClave, despacho.Clave);
        AgregarParametro(parametros, DespachoFarmacia.ColumnaCirugiaId, despacho.CirugiaId);
        AgregarParametro(parametros, DespachoFarmacia.ColumnaFolioReferencia, despacho.FolioReferencia);
        AgregarParametro(parametros, DespachoFarmacia.ColumnaFolioDespacho, despacho.FolioDespacho);
        AgregarParametro(parametros, DespachoFarmacia.ColumnaEstadoFarmacia, despacho.EstadoFarmacia);
        AgregarParametro(parametros, DespachoFarmacia.ColumnaAnestesiologoUuid, despacho.AnestesiologoUuid);
        AgregarParametro(parametros, DespachoFarmacia.ColumnaAlergiasValidadas, despacho.AlergiasValidadas);
        AgregarParametro(parametros, DespachoFarmacia.ColumnaResponsable, despacho.Responsable);
        AgregarParametro(parametros, DespachoFarmacia.ColumnaSolicitadoEn, despacho.SolicitadoEn);
        return await transaccion.Connection!.ExecuteScalarAsync<long>(
            new CommandDefinition(Insertar, parametros, transaccion, cancellationToken: cancelacion));
    }

    public async Task InsertarMedicamentosAsync(
        DbTransaction transaccion, long despachoId, List<MedicamentoDespacho> medicamentos, CancellationToken cancelacion)
    {
        foreach (var medicamento in medicamentos)
        {
            var parametros = new DynamicParameters();
            AgregarParametro(parametros, MedicamentoDespacho.ColumnaDespachoId, despachoId);
            AgregarParametro(parametros, MedicamentoDespacho.ColumnaClaveMedicamento, medicamento.ClaveMedicamento);
            AgregarParametro(parametros, MedicamentoDespacho.ColumnaDosis, medicamento.Dosis);
            AgregarParametro(parametros, MedicamentoDespacho.ColumnaVia, medicamento.ViaAdministracion);
            AgregarParametro(parametros, MedicamentoDespacho.ColumnaCantidad, medicamento.Cantidad);
            await transaccion.Connection!.ExecuteAsync(
                new CommandDefinition(InsertarMedicamento, parametros, transaccion, cancellationToken: cancelacion));
        }
    }
}
