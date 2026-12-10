using System.Data.Common;
using Quirofano.Api.Domain.Entidades;
using Quirofano.Api.Domain.POCOS;

namespace Quirofano.Api.Presenters.Interfaces;

public interface IEstudiosImagenRepository : IRepository<EstudioImagen>
{
    /// <summary>La cirugía con su paciente y su sala; null si no existe.</summary>
    Task<CirugiaParaEstudio?> ObtenerCirugiaAsync(DbConnection conexion, string folio, CancellationToken cancelacion);

    /// <summary>Los estudios de la cirugía, en el orden en que se pidieron.</summary>
    Task<List<EstudioImagen>> ConsultarAsync(DbConnection conexion, long cirugiaId, CancellationToken cancelacion);

    /// <summary>El estudio de la cirugía con ese folio de Imagenología; null si no es de ella.</summary>
    Task<EstudioImagen?> ObtenerAsync(DbConnection conexion, long cirugiaId, string folioImagenologia, CancellationToken cancelacion);

    Task InsertarAsync(DbConnection conexion, EstudioImagen estudio, CancellationToken cancelacion);
}
