namespace Quirofano.Web.Test.BaseDatos;

/// <summary>Salas, cirugía y equipo de prueba de la Web (QX-01). SALA-01 a SALA-05 vienen de los datos iniciales.</summary>
public static class SalasWebPrueba
{
    public const string ParaEstado = "SALA-W01";
    public const string ConCirugia = "SALA-W02";
    public const string Folio = "QX-W-0001";
    public const string PersonalAsignado = "0193a5b0-0000-7000-8000-0000000000a1";
    public const string PersonalSinAsignar = "0193a5b0-0000-7000-8000-0000000000a2";

    public const string Sql = $"""
        INSERT INTO salas (clave_sala, nombre, tipo, estado) VALUES
            ('{ParaEstado}', 'Sala web para estados', 'GENERAL', 'DISPONIBLE'),
            ('{ConCirugia}', 'Sala web con cirugía', 'URGENCIAS', 'EN_USO');
        INSERT INTO cirugias (folio, sala_id, estado)
            SELECT '{Folio}', id, 'EN_CURSO' FROM salas WHERE clave_sala = '{ConCirugia}';
        INSERT INTO equipo_quirurgico (cirugia_id, personal_uuid)
            SELECT id, '{PersonalAsignado}' FROM cirugias WHERE folio = '{Folio}';
        """;
}
