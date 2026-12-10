using System.Data.Common;
using Dapper;
using Quirofano.Api.Domain.Entidades;
using Quirofano.Api.Domain.POCOS;
using Quirofano.Api.Presenters.Interfaces;

namespace Quirofano.Api.Infraestructura.Repository;

public sealed class EstudiosImagenRepository : Repository<EstudioImagen>, IEstudiosImagenRepository
{
    private static readonly string ConsultaCirugia =
        $"""
        SELECT c.{Cirugia.ColumnaId.Nombre} AS {nameof(CirugiaParaEstudio.Id)},
               c.{Cirugia.ColumnaFolio.Nombre} AS {nameof(CirugiaParaEstudio.Folio)},
               c.{Cirugia.ColumnaEstado.Nombre} AS {nameof(CirugiaParaEstudio.Estado)},
               s.{SolicitudCirugia.ColumnaPacienteUuid.Nombre} AS {nameof(CirugiaParaEstudio.PacienteUuid)},
               sa.{Sala.ColumnaClaveSala.Nombre} AS {nameof(CirugiaParaEstudio.ClaveSala)}
        FROM {Cirugia.Tabla} c
        JOIN {SolicitudCirugia.Tabla} s ON s.{SolicitudCirugia.ColumnaId.Nombre} = c.{Cirugia.ColumnaSolicitudId.Nombre}
        JOIN {Sala.Tabla} sa ON sa.{Sala.ColumnaId.Nombre} = c.{Cirugia.ColumnaSalaId.Nombre}
        WHERE c.{Cirugia.ColumnaFolio.Nombre} = @{Cirugia.ColumnaFolio.Nombre}
        """;

    private static readonly string Columnas =
        $"""
        {EstudioImagen.ColumnaClave.Nombre} AS {nameof(EstudioImagen.Clave)},
        {EstudioImagen.ColumnaEstudio.Nombre} AS {nameof(EstudioImagen.Estudio)},
        {EstudioImagen.ColumnaIndicaciones.Nombre} AS {nameof(EstudioImagen.Indicaciones)},
        {EstudioImagen.ColumnaCirujanoUuid.Nombre} AS {nameof(EstudioImagen.CirujanoUuid)},
        {EstudioImagen.ColumnaFolioImagenologia.Nombre} AS {nameof(EstudioImagen.FolioImagenologia)},
        {EstudioImagen.ColumnaResponsable.Nombre} AS {nameof(EstudioImagen.Responsable)},
        {EstudioImagen.ColumnaSolicitadoEn.Nombre} AS {nameof(EstudioImagen.SolicitadoEn)}
        """;

    private static readonly string ConsultaEstudios =
        $"""
        SELECT {Columnas}
        FROM {EstudioImagen.Tabla}
        WHERE {EstudioImagen.ColumnaCirugiaId.Nombre} = @{EstudioImagen.ColumnaCirugiaId.Nombre}
        ORDER BY {EstudioImagen.ColumnaId.Nombre}
        """;

    private static readonly string ConsultaEstudio =
        $"""
        SELECT {Columnas}
        FROM {EstudioImagen.Tabla}
        WHERE {EstudioImagen.ColumnaCirugiaId.Nombre} = @{EstudioImagen.ColumnaCirugiaId.Nombre}
          AND {EstudioImagen.ColumnaFolioImagenologia.Nombre} = @{EstudioImagen.ColumnaFolioImagenologia.Nombre}
        """;

    private static readonly string Insertar =
        $"""
        INSERT INTO {EstudioImagen.Tabla} ({EstudioImagen.ColumnaClave.Nombre}, {EstudioImagen.ColumnaCirugiaId.Nombre},
            {EstudioImagen.ColumnaEstudio.Nombre}, {EstudioImagen.ColumnaIndicaciones.Nombre}, {EstudioImagen.ColumnaCirujanoUuid.Nombre},
            {EstudioImagen.ColumnaFolioImagenologia.Nombre}, {EstudioImagen.ColumnaResponsable.Nombre}, {EstudioImagen.ColumnaSolicitadoEn.Nombre})
        VALUES (@{EstudioImagen.ColumnaClave.Nombre}, @{EstudioImagen.ColumnaCirugiaId.Nombre},
            @{EstudioImagen.ColumnaEstudio.Nombre}, @{EstudioImagen.ColumnaIndicaciones.Nombre}, @{EstudioImagen.ColumnaCirujanoUuid.Nombre},
            @{EstudioImagen.ColumnaFolioImagenologia.Nombre}, @{EstudioImagen.ColumnaResponsable.Nombre}, @{EstudioImagen.ColumnaSolicitadoEn.Nombre})
        """;

    public async Task<CirugiaParaEstudio?> ObtenerCirugiaAsync(DbConnection conexion, string folio, CancellationToken cancelacion)
    {
        var parametros = new DynamicParameters();
        AgregarParametro(parametros, Cirugia.ColumnaFolio, folio);
        return await conexion.QuerySingleOrDefaultAsync<CirugiaParaEstudio>(new CommandDefinition(ConsultaCirugia, parametros, cancellationToken: cancelacion));
    }

    public async Task<List<EstudioImagen>> ConsultarAsync(DbConnection conexion, long cirugiaId, CancellationToken cancelacion)
    {
        var parametros = new DynamicParameters();
        AgregarParametro(parametros, EstudioImagen.ColumnaCirugiaId, cirugiaId);
        var estudios = await conexion.QueryAsync<EstudioImagen>(new CommandDefinition(ConsultaEstudios, parametros, cancellationToken: cancelacion));
        return estudios.ToList();
    }

    public async Task<EstudioImagen?> ObtenerAsync(DbConnection conexion, long cirugiaId, string folioImagenologia, CancellationToken cancelacion)
    {
        var parametros = new DynamicParameters();
        AgregarParametro(parametros, EstudioImagen.ColumnaCirugiaId, cirugiaId);
        AgregarParametro(parametros, EstudioImagen.ColumnaFolioImagenologia, folioImagenologia);
        return await conexion.QuerySingleOrDefaultAsync<EstudioImagen>(new CommandDefinition(ConsultaEstudio, parametros, cancellationToken: cancelacion));
    }

    public async Task InsertarAsync(DbConnection conexion, EstudioImagen estudio, CancellationToken cancelacion)
    {
        var parametros = new DynamicParameters();
        AgregarParametro(parametros, EstudioImagen.ColumnaClave, estudio.Clave);
        AgregarParametro(parametros, EstudioImagen.ColumnaCirugiaId, estudio.CirugiaId);
        AgregarParametro(parametros, EstudioImagen.ColumnaEstudio, estudio.Estudio);
        AgregarParametro(parametros, EstudioImagen.ColumnaIndicaciones, estudio.Indicaciones);
        AgregarParametro(parametros, EstudioImagen.ColumnaCirujanoUuid, estudio.CirujanoUuid);
        AgregarParametro(parametros, EstudioImagen.ColumnaFolioImagenologia, estudio.FolioImagenologia);
        AgregarParametro(parametros, EstudioImagen.ColumnaResponsable, estudio.Responsable);
        AgregarParametro(parametros, EstudioImagen.ColumnaSolicitadoEn, estudio.SolicitadoEn);
        await conexion.ExecuteAsync(new CommandDefinition(Insertar, parametros, cancellationToken: cancelacion));
    }
}
