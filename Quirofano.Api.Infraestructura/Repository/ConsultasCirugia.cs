using Quirofano.Api.Domain.Entidades;
using Quirofano.Api.Domain.POCOS;

namespace Quirofano.Api.Infraestructura.Repository;

/// <summary>Consultas de la cirugía que comparten varios repositorios.</summary>
internal static class ConsultasCirugia
{
    /// <summary>La cirugía con su paciente, su reserva de cama y el nombre de su procedimiento, por folio.</summary>
    public static readonly string ConPaciente =
        $"""
        SELECT c.{Cirugia.ColumnaId.Nombre} AS {nameof(CirugiaConPaciente.Id)},
               c.{Cirugia.ColumnaClave.Nombre} AS {nameof(CirugiaConPaciente.Clave)},
               c.{Cirugia.ColumnaFolio.Nombre} AS {nameof(CirugiaConPaciente.Folio)},
               c.{Cirugia.ColumnaEstado.Nombre} AS {nameof(CirugiaConPaciente.Estado)},
               c.{Cirugia.ColumnaFolioReservaCama.Nombre} AS {nameof(CirugiaConPaciente.FolioReservaCama)},
               s.{SolicitudCirugia.ColumnaPacienteUuid.Nombre} AS {nameof(CirugiaConPaciente.PacienteUuid)},
               p.{Procedimiento.ColumnaNombre.Nombre} AS {nameof(CirugiaConPaciente.Procedimiento)}
        FROM {Cirugia.Tabla} c
        JOIN {SolicitudCirugia.Tabla} s ON s.{SolicitudCirugia.ColumnaId.Nombre} = c.{Cirugia.ColumnaSolicitudId.Nombre}
        JOIN {Procedimiento.Tabla} p ON p.{Procedimiento.ColumnaId.Nombre} = s.{SolicitudCirugia.ColumnaProcedimientoId.Nombre}
        WHERE c.{Cirugia.ColumnaFolio.Nombre} = @{Cirugia.ColumnaFolio.Nombre}
        """;
}
