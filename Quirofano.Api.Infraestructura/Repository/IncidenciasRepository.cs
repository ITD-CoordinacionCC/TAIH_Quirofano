using System.Data.Common;
using Dapper;
using Quirofano.Api.Domain.Entidades;
using Quirofano.Api.Domain.POCOS;
using Quirofano.Api.Presenters.Interfaces;

namespace Quirofano.Api.Infraestructura.Repository;

public sealed class IncidenciasRepository : Repository<Incidencia>, IIncidenciasRepository
{
    private static readonly string ConsultaCirugia =
        $"""
        SELECT c.{Cirugia.ColumnaId.Nombre} AS {nameof(CirugiaConPaciente.Id)},
               c.{Cirugia.ColumnaFolio.Nombre} AS {nameof(CirugiaConPaciente.Folio)},
               so.{SolicitudCirugia.ColumnaPacienteUuid.Nombre} AS {nameof(CirugiaConPaciente.PacienteUuid)}
        FROM {Cirugia.Tabla} c
        JOIN {SolicitudCirugia.Tabla} so ON so.{SolicitudCirugia.ColumnaId.Nombre} = c.{Cirugia.ColumnaSolicitudId.Nombre}
        WHERE c.{Cirugia.ColumnaFolio.Nombre} = @{Cirugia.ColumnaFolio.Nombre}
        """;

    private static readonly string ReservarNumero =
        $"""
        UPDATE {Cirugia.Tabla}
        SET {Cirugia.ColumnaUltimoNumeroIncidencia.Nombre} = {Cirugia.ColumnaUltimoNumeroIncidencia.Nombre} + 1
        WHERE {Cirugia.ColumnaId.Nombre} = @{Cirugia.ColumnaId.Nombre}
        RETURNING {Cirugia.ColumnaUltimoNumeroIncidencia.Nombre}
        """;

    private static readonly string Insertar =
        $"""
        INSERT INTO {Incidencia.Tabla} ({Incidencia.ColumnaClave.Nombre}, {Incidencia.ColumnaCirugiaId.Nombre},
            {Incidencia.ColumnaNumero.Nombre}, {Incidencia.ColumnaTipo.Nombre}, {Incidencia.ColumnaDescripcion.Nombre},
            {Incidencia.ColumnaOcurrioEn.Nombre}, {Incidencia.ColumnaAutorUuid.Nombre}, {Incidencia.ColumnaFolioDocumento.Nombre},
            {Incidencia.ColumnaResponsable.Nombre}, {Incidencia.ColumnaRegistradaEn.Nombre})
        VALUES (@{Incidencia.ColumnaClave.Nombre}, @{Incidencia.ColumnaCirugiaId.Nombre},
            @{Incidencia.ColumnaNumero.Nombre}, @{Incidencia.ColumnaTipo.Nombre}, @{Incidencia.ColumnaDescripcion.Nombre},
            @{Incidencia.ColumnaOcurrioEn.Nombre}, @{Incidencia.ColumnaAutorUuid.Nombre}, @{Incidencia.ColumnaFolioDocumento.Nombre},
            @{Incidencia.ColumnaResponsable.Nombre}, @{Incidencia.ColumnaRegistradaEn.Nombre})
        """;

    public async Task<CirugiaConPaciente?> ObtenerCirugiaAsync(DbConnection conexion, string folio, CancellationToken cancelacion)
    {
        var parametros = new DynamicParameters();
        AgregarParametro(parametros, Cirugia.ColumnaFolio, folio);
        return await conexion.QuerySingleOrDefaultAsync<CirugiaConPaciente>(
            new CommandDefinition(ConsultaCirugia, parametros, cancellationToken: cancelacion));
    }

    public async Task<int> ReservarNumeroAsync(DbConnection conexion, long cirugiaId, CancellationToken cancelacion)
    {
        var parametros = new DynamicParameters();
        AgregarParametro(parametros, Cirugia.ColumnaId, cirugiaId);
        return await conexion.ExecuteScalarAsync<int>(new CommandDefinition(ReservarNumero, parametros, cancellationToken: cancelacion));
    }

    public async Task InsertarAsync(DbConnection conexion, Incidencia incidencia, CancellationToken cancelacion)
    {
        var parametros = new DynamicParameters();
        AgregarParametro(parametros, Incidencia.ColumnaClave, incidencia.Clave);
        AgregarParametro(parametros, Incidencia.ColumnaCirugiaId, incidencia.CirugiaId);
        AgregarParametro(parametros, Incidencia.ColumnaNumero, incidencia.Numero);
        AgregarParametro(parametros, Incidencia.ColumnaTipo, incidencia.Tipo);
        AgregarParametro(parametros, Incidencia.ColumnaDescripcion, incidencia.Descripcion);
        AgregarParametro(parametros, Incidencia.ColumnaOcurrioEn, incidencia.OcurrioEn);
        AgregarParametro(parametros, Incidencia.ColumnaAutorUuid, incidencia.AutorUuid);
        AgregarParametro(parametros, Incidencia.ColumnaFolioDocumento, incidencia.FolioDocumento);
        AgregarParametro(parametros, Incidencia.ColumnaResponsable, incidencia.Responsable);
        AgregarParametro(parametros, Incidencia.ColumnaRegistradaEn, incidencia.RegistradaEn);
        await conexion.ExecuteAsync(new CommandDefinition(Insertar, parametros, cancellationToken: cancelacion));
    }
}
