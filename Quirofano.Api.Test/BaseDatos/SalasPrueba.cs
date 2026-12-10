namespace Quirofano.Api.Test.BaseDatos;

/// <summary>
/// Salas, cirugías y equipo de prueba (QX-01). Cada escenario usa su propia sala o persona, para
/// que el orden de las pruebas no importe. Las salas SALA-01 a SALA-05 vienen de los datos
/// iniciales (003_datos_iniciales.sql).
/// </summary>
public static class SalasPrueba
{
    public const string ParaEstado = "SALA-T01";
    public const string ConCirugia = "SALA-T02";
    public const string SinCambios = "SALA-T03";
    public const string EstadoSinCambios = "EN_MANTENIMIENTO";
    public const string FolioEnCurso = "QX-T-0001";
    public const string FolioEnPreparacion = "QX-T-0003";

    /// <summary>Asignado a QX-T-0001, en curso en SALA-T02.</summary>
    public const string PersonalEnCurso = "0193a5b0-0000-7000-8000-000000000001";

    /// <summary>Sin asignación en ninguna cirugía.</summary>
    public const string PersonalSinAsignar = "0193a5b0-0000-7000-8000-000000000002";

    /// <summary>Asignado a QX-T-0002, ya terminada, en SALA-T02.</summary>
    public const string PersonalCirugiaTerminada = "0193a5b0-0000-7000-8000-000000000003";

    /// <summary>Asignado a QX-T-0003, en preparación en SALA-T03 (no en SALA-T02).</summary>
    public const string PersonalEnPreparacion = "0193a5b0-0000-7000-8000-000000000004";

    public const string Sql = $"""
        INSERT INTO salas (clave_sala, nombre, tipo, estado) VALUES
            ('{ParaEstado}', 'Sala de prueba para estados', 'GENERAL', 'DISPONIBLE'),
            ('{ConCirugia}', 'Sala de prueba con cirugía', 'URGENCIAS', 'EN_USO'),
            ('{SinCambios}', 'Sala de prueba sin cambios', 'GENERAL', '{EstadoSinCambios}');
        INSERT INTO cirugias (folio, sala_id, estado)
            SELECT '{FolioEnCurso}', id, 'EN_CURSO' FROM salas WHERE clave_sala = '{ConCirugia}';
        INSERT INTO cirugias (folio, sala_id, estado)
            SELECT 'QX-T-0002', id, 'TERMINADA' FROM salas WHERE clave_sala = '{ConCirugia}';
        INSERT INTO cirugias (folio, sala_id, estado)
            SELECT '{FolioEnPreparacion}', id, 'EN_PREPARACION' FROM salas WHERE clave_sala = '{SinCambios}';
        INSERT INTO equipo_quirurgico (cirugia_id, personal_uuid)
            SELECT id, '{PersonalEnCurso}' FROM cirugias WHERE folio = '{FolioEnCurso}';
        INSERT INTO equipo_quirurgico (cirugia_id, personal_uuid)
            SELECT id, '{PersonalCirugiaTerminada}' FROM cirugias WHERE folio = 'QX-T-0002';
        INSERT INTO equipo_quirurgico (cirugia_id, personal_uuid)
            SELECT id, '{PersonalEnPreparacion}' FROM cirugias WHERE folio = '{FolioEnPreparacion}';
        """;
}
