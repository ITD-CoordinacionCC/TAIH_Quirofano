using System.Data.Common;
using Dapper;
using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Domain.Entidades;
using Quirofano.Api.Domain.POCOS;
using Quirofano.Api.Presenters.Interfaces;

namespace Quirofano.Api.Infraestructura.Repository;

/// <summary>
/// La ficha de una cirugía (QX-19) en una sola ida a la base: su renglón y sus listas. Ninguna
/// consulta selecciona columnas con contenido clínico.
/// </summary>
public sealed class FichaCirugiaRepository : Repository<Cirugia>, IFichaCirugiaRepository
{
    private static readonly string Cirugias =
        $"FROM {Cirugia.Tabla} c WHERE c.{Cirugia.ColumnaFolio.Nombre} = @{Cirugia.ColumnaFolio.Nombre}";

    private static readonly string Datos =
        $"""
        SELECT c.{Cirugia.ColumnaFolio.Nombre} AS {nameof(FichaDeCirugia.Folio)},
               s.{SolicitudCirugia.ColumnaPacienteUuid.Nombre} AS {nameof(FichaDeCirugia.PacienteUuid)},
               sa.{Sala.ColumnaClaveSala.Nombre} AS {nameof(FichaDeCirugia.ClaveSala)},
               p.{Procedimiento.ColumnaNombre.Nombre} AS {nameof(FichaDeCirugia.Procedimiento)},
               s.{SolicitudCirugia.ColumnaTipoCirugia.Nombre} AS {nameof(FichaDeCirugia.TipoCirugia)},
               c.{Cirugia.ColumnaInicioProgramado.Nombre} AS {nameof(FichaDeCirugia.InicioProgramado)},
               c.{Cirugia.ColumnaFinProgramado.Nombre} AS {nameof(FichaDeCirugia.FinProgramado)},
               c.{Cirugia.ColumnaEstado.Nombre} AS {nameof(FichaDeCirugia.Estado)},
               c.{Cirugia.ColumnaMotivoCancelacion.Nombre} AS {nameof(FichaDeCirugia.MotivoCancelacion)},
               (SELECT m.{MovimientoCirugia.ColumnaMotivo.Nombre} FROM {MovimientoCirugia.Tabla} m
                 WHERE m.{MovimientoCirugia.ColumnaCirugiaId.Nombre} = c.{Cirugia.ColumnaId.Nombre}
                   AND m.{MovimientoCirugia.ColumnaTipo.Nombre} = '{MovimientosCirugia.Suspension}'
                 ORDER BY m.{MovimientoCirugia.ColumnaId.Nombre} DESC LIMIT 1) AS {nameof(FichaDeCirugia.MotivoSuspension)},
               c.{Cirugia.ColumnaEncargadoVerificacion.Nombre} AS {nameof(FichaDeCirugia.Encargado)},
               (SELECT v.{VerificacionPreoperatoria.ColumnaResultado.Nombre} FROM {VerificacionPreoperatoria.Tabla} v
                 WHERE v.{VerificacionPreoperatoria.ColumnaCirugiaId.Nombre} = c.{Cirugia.ColumnaId.Nombre}
                 ORDER BY v.{VerificacionPreoperatoria.ColumnaId.Nombre} DESC LIMIT 1) AS {nameof(FichaDeCirugia.ResultadoVerificacion)},
               EXISTS (SELECT 1 FROM {ConteoQuirurgico.Tabla} t
                 WHERE t.{ConteoQuirurgico.ColumnaCirugiaId.Nombre} = c.{Cirugia.ColumnaId.Nombre}) AS {nameof(FichaDeCirugia.ConteoRegistrado)},
               EXISTS (SELECT 1 FROM {RegistroAnestesico.Tabla} a
                 WHERE a.{RegistroAnestesico.ColumnaCirugiaId.Nombre} = c.{Cirugia.ColumnaId.Nombre}) AS {nameof(FichaDeCirugia.AnestesiaRegistrada)},
               EXISTS (SELECT 1 FROM {NotaPostoperatoriaRegistrada.Tabla} n
                 WHERE n.{NotaPostoperatoriaRegistrada.ColumnaCirugiaId.Nombre} = c.{Cirugia.ColumnaId.Nombre}) AS {nameof(FichaDeCirugia.NotaRegistrada)},
               s.{SolicitudCirugia.ColumnaFolio.Nombre} AS {nameof(FichaDeCirugia.FolioSolicitud)},
               s.{SolicitudCirugia.ColumnaModuloOrigen.Nombre} AS {nameof(FichaDeCirugia.ModuloOrigen)},
               s.{SolicitudCirugia.ColumnaFolioReferencia.Nombre} AS {nameof(FichaDeCirugia.FolioReferencia)},
               c.{Cirugia.ColumnaFolioReservaCama.Nombre} AS {nameof(FichaDeCirugia.FolioReservaCama)},
               e.{EntregaRecuperacion.ColumnaFolioIngreso.Nombre} AS {nameof(FichaDeCirugia.FolioIngreso)},
               (SELECT n.{NotaPostoperatoriaRegistrada.ColumnaFolioDocumento.Nombre} FROM {NotaPostoperatoriaRegistrada.Tabla} n
                 WHERE n.{NotaPostoperatoriaRegistrada.ColumnaCirugiaId.Nombre} = c.{Cirugia.ColumnaId.Nombre}) AS {nameof(FichaDeCirugia.DocumentoNota)},
               (SELECT a.{RegistroAnestesico.ColumnaFolioDocumento.Nombre} FROM {RegistroAnestesico.Tabla} a
                 WHERE a.{RegistroAnestesico.ColumnaCirugiaId.Nombre} = c.{Cirugia.ColumnaId.Nombre}) AS {nameof(FichaDeCirugia.DocumentoAnestesia)}
        FROM {Cirugia.Tabla} c
        JOIN {Sala.Tabla} sa ON sa.{Sala.ColumnaId.Nombre} = c.{Cirugia.ColumnaSalaId.Nombre}
        JOIN {SolicitudCirugia.Tabla} s ON s.{SolicitudCirugia.ColumnaId.Nombre} = c.{Cirugia.ColumnaSolicitudId.Nombre}
        JOIN {Procedimiento.Tabla} p ON p.{Procedimiento.ColumnaId.Nombre} = s.{SolicitudCirugia.ColumnaProcedimientoId.Nombre}
        LEFT JOIN {EntregaRecuperacion.Tabla} e ON e.{EntregaRecuperacion.ColumnaCirugiaId.Nombre} = c.{Cirugia.ColumnaId.Nombre}
        WHERE c.{Cirugia.ColumnaFolio.Nombre} = @{Cirugia.ColumnaFolio.Nombre}
        """;

    private static readonly string Roles =
        $"""
        SELECT DISTINCT x.{EquipoQuirurgico.ColumnaRol.Nombre} FROM {EquipoQuirurgico.Tabla} x
        WHERE x.{EquipoQuirurgico.ColumnaCirugiaId.Nombre} IN (SELECT c.{Cirugia.ColumnaId.Nombre} {Cirugias})
        ORDER BY 1
        """;

    private static readonly string Fases = Lista(
        FaseCirugiaSegura.Tabla, FaseCirugiaSegura.ColumnaFase, FaseCirugiaSegura.ColumnaCirugiaId, FaseCirugiaSegura.ColumnaId);

    /// <summary>La reserva de la cirugía, la que pidió el módulo de origen y los pedidos urgentes.</summary>
    private static readonly string Sangre =
        $"""
        SELECT c.{Cirugia.ColumnaFolioBancoSangre.Nombre} {Cirugias} AND c.{Cirugia.ColumnaFolioBancoSangre.Nombre} IS NOT NULL
        UNION ALL
        SELECT x.{SangreEstabilizacion.ColumnaFolioBancoSangre.Nombre} FROM {SangreEstabilizacion.Tabla} x
        WHERE x.{SangreEstabilizacion.ColumnaSolicitudId.Nombre} IN (SELECT c.{Cirugia.ColumnaSolicitudId.Nombre} {Cirugias})
        UNION ALL
        {Lista(PedidoSangreAdicional.Tabla, PedidoSangreAdicional.ColumnaFolioBancoSangre,
            PedidoSangreAdicional.ColumnaCirugiaId, PedidoSangreAdicional.ColumnaId)}
        """;

    private static readonly string Despachos = Lista(
        DespachoFarmacia.Tabla, DespachoFarmacia.ColumnaFolioDespacho, DespachoFarmacia.ColumnaCirugiaId, DespachoFarmacia.ColumnaId);

    private static readonly string Estudios = Lista(
        EstudioImagen.Tabla, EstudioImagen.ColumnaFolioImagenologia, EstudioImagen.ColumnaCirugiaId, EstudioImagen.ColumnaId);

    private static readonly string Incidencias = Lista(
        Incidencia.Tabla, Incidencia.ColumnaFolioDocumento, Incidencia.ColumnaCirugiaId, Incidencia.ColumnaNumero);

    private static readonly string Consulta = string.Join(";\n", Datos, Roles, Fases, Sangre, Despachos, Estudios, Incidencias);

    public async Task<FichaDeCirugia?> ObtenerAsync(DbConnection conexion, string folio, CancellationToken cancelacion)
    {
        var parametros = new DynamicParameters();
        AgregarParametro(parametros, Cirugia.ColumnaFolio, folio);
        await using var resultados = await conexion.QueryMultipleAsync(
            new CommandDefinition(Consulta, parametros, cancellationToken: cancelacion));
        var ficha = await resultados.ReadSingleOrDefaultAsync<FichaDeCirugia>();
        if (ficha is null)
        {
            return null;
        }

        ficha.RolesEquipo = (await resultados.ReadAsync<string>()).ToList();
        ficha.Fases = (await resultados.ReadAsync<string>()).ToList();
        ficha.Sangre = (await resultados.ReadAsync<string>()).ToList();
        ficha.Despachos = (await resultados.ReadAsync<string>()).ToList();
        ficha.EstudiosImagen = (await resultados.ReadAsync<string>()).ToList();
        ficha.DocumentosIncidencias = (await resultados.ReadAsync<string>()).ToList();
        return ficha;
    }

    /// <summary>Una columna de los renglones de la cirugía en una tabla hija, en el orden en que se guardaron.</summary>
    private static string Lista(string tabla, Columna dato, Columna cirugiaId, Columna orden) =>
        $"""
        (SELECT x.{dato.Nombre} FROM {tabla} x
         WHERE x.{cirugiaId.Nombre} IN (SELECT c.{Cirugia.ColumnaId.Nombre} {Cirugias})
         ORDER BY x.{orden.Nombre})
        """;
}
