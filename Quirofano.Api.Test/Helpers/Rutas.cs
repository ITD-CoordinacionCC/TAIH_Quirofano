namespace Quirofano.Api.Test.Helpers;

public static class Rutas
{
    public const string Salud = "/salud";
    public const string Token = "/api/auth/token";
    public const string InternaSinEndpoint = "/api/interna/sin-endpoint";
    public const string ExternaSinEndpoint = "/api/externa/v1/sin-endpoint";
    public const string Salas = "/api/interna/salas";
    public const string SolicitudesExterna = "/api/externa/v1/solicitudes-cirugia";
    public const string SolicitudesInterna = "/api/interna/solicitudes-cirugia";
    public const string Procedimientos = "/api/externa/v1/procedimientos";

    public const string Cirugias = "/api/interna/cirugias";
    public const string Programa = "/api/interna/programa";
    public const string Bitacora = "/api/interna/bitacora";
    public const string Requisiciones = "/api/interna/requisiciones";

    public static string Incidencias(string folioCirugia) => $"/api/interna/cirugias/{folioCirugia}/incidencias";

    public static string Medicamentos(string folioCirugia) => $"/api/interna/cirugias/{folioCirugia}/medicamentos";
    public const string ProgramaExterno = "/api/externa/v1/cirugias";
    public const string BitacoraAccesos = "/api/externa/v1/bitacora-accesos";

    public static string CirugiaSegura(string folioCirugia) => $"{Cirugias}/{folioCirugia}/cirugia-segura";

    public static string Fase(string folioCirugia, string fase) => $"{CirugiaSegura(folioCirugia)}/{fase}";

    public static string Anestesia(string folioCirugia) => $"{Cirugias}/{folioCirugia}/anestesia";

    public static string Nota(string folioCirugia) => $"{Cirugias}/{folioCirugia}/nota-postoperatoria";

    public static string Entrega(string folioCirugia) => $"{Cirugias}/{folioCirugia}/entrega";

    public static string Verificacion(string folioCirugia) => $"{Cirugias}/{folioCirugia}/verificacion";

    public static string Encargado(string folioCirugia) => $"{Verificacion(folioCirugia)}/encargado";

    public static string Equipo(string folioCirugia) => $"{Cirugias}/{folioCirugia}/equipo";

    public static string Conteo(string folioCirugia) => $"{Cirugias}/{folioCirugia}/conteo";

    public static string Terminacion(string folioCirugia) => $"{Cirugias}/{folioCirugia}/terminacion";

    public static string Ficha(string folioCirugia) => $"{Cirugias}/{folioCirugia}/ficha";

    public static string Consumos(string folioCirugia) => $"{Cirugias}/{folioCirugia}/consumos";

    public static string EstudiosImagen(string folioCirugia) => $"{Cirugias}/{folioCirugia}/estudios-imagen";

    public static string EstudioImagen(string folioCirugia, string folioImagenologia) => $"{EstudiosImagen(folioCirugia)}/{folioImagenologia}";

    public static string Sangre(string folioCirugia) => $"{Cirugias}/{folioCirugia}/sangre";

    public static string SangreAdicional(string folioCirugia) => $"{Sangre(folioCirugia)}/adicionales";

    public static string ProgramacionCirugia(string folioCirugia) => $"{Cirugias}/{folioCirugia}/programacion";

    public static string Reprogramacion(string folioCirugia) => $"{Cirugias}/{folioCirugia}/reprogramacion";

    public static string Suspension(string folioCirugia) => $"{Cirugias}/{folioCirugia}/suspension";

    public static string Cancelacion(string folioCirugia) => $"{Cirugias}/{folioCirugia}/cancelacion";

    public static string Rechazo(string folio) => $"{SolicitudesInterna}/{folio}/rechazo";

    public static string Programacion(string folio) => $"{SolicitudesInterna}/{folio}/programacion";

    public static string EstadoSolicitud(string folio) => $"{SolicitudesExterna}/{folio}";

    public static string EstadoSala(string claveSala) => $"{Salas}/{claveSala}/estado";

    public static string AccesoSala(string claveSala, string personalUuid) => $"{Salas}/{claveSala}/accesos/{personalUuid}";
}
