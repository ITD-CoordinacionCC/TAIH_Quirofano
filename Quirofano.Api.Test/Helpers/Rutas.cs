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

    public static string Rechazo(string folio) => $"{SolicitudesInterna}/{folio}/rechazo";

    public static string EstadoSala(string claveSala) => $"{Salas}/{claveSala}/estado";

    public static string AccesoSala(string claveSala, string personalUuid) => $"{Salas}/{claveSala}/accesos/{personalUuid}";
}
