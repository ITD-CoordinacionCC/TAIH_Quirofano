namespace Quirofano.Web.Test.Helpers;

public static class Rutas
{
    public const string Salud = "/salud";
    public const string Inicio = "/";
    public const string Login = "/Login";
    public const string LoginConRegreso = "/Login?ReturnUrl=%2F";
    public const string Salir = "/Login?handler=Salir";
    public const string Error = "/Error";
    public const string Salas = "/Salas";
    public const string Registrar = "/Salas?handler=Registrar";
    public const string CambiarEstado = "/Salas?handler=CambiarEstado";
    public const string Acceso = "/Salas/Acceso";
    public const string Solicitudes = "/Solicitudes";
    public const string Rechazar = "/Solicitudes?handler=Rechazar";
    public const string Programar = "/Solicitudes?handler=Programar";
    public const string Equipo = "/Cirugias/Equipo";
    public const string Asignar = "/Cirugias/Equipo?handler=Asignar";
    public const string CirugiaSegura = "/Cirugias/CirugiaSegura";
    public const string RegistrarFase = "/Cirugias/CirugiaSegura?handler=Fase";
    public const string RegistrarConteo = "/Cirugias/CirugiaSegura?handler=Conteo";
    public const string Terminar = "/Cirugias/CirugiaSegura?handler=Terminar";

    public const string Verificacion = "/Cirugias/Verificacion";
    public const string AsignarEncargado = "/Cirugias/Verificacion?handler=Encargado";
    public const string Verificar = "/Cirugias/Verificacion?handler=Verificar";

    public const string Anestesia = "/Cirugias/Anestesia";

    public static string AnestesiaDe(string folio) => $"{Anestesia}?folio={folio}";

    public const string Programa = "/Cirugias/Programa";

    public const string Ficha = "/Cirugias/Ficha";

    public static string FichaDe(string folio) => $"{Ficha}?folio={folio}";

    public const string Bitacora = "/Salas/Bitacora";

    public const string Reposicion = "/Salas/Reposicion";

    public const string Consumos = "/Cirugias/Consumos";

    public static string ConsumosDe(string folio) => $"{Consumos}?folio={folio}";

    public const string Imagen = "/Cirugias/Imagen";

    public static string ImagenDe(string folio) => $"{Imagen}?folio={folio}";

    public static string ConfirmarImagen(string folio, string folioImagenologia) => $"{ImagenDe(folio)}&confirmar={folioImagenologia}";

    public const string Sangre = "/Cirugias/Sangre";

    public static string SangreDe(string folio) => $"{Sangre}?folio={folio}";

    public const string ProgramacionCirugia = "/Cirugias/Programacion";

    public static string ProgramacionCirugiaDe(string folio) => $"{ProgramacionCirugia}?folio={folio}";

    public static string CambioProgramacion(string handler) => $"{ProgramacionCirugia}?handler={handler}";

    public const string Incidencias = "/Cirugias/Incidencias";

    public static string IncidenciasDe(string folio) => $"{Incidencias}?folio={folio}";

    public const string Medicamentos = "/Cirugias/Medicamentos";

    public static string MedicamentosDe(string folio) => $"{Medicamentos}?folio={folio}";

    public const string Nota = "/Cirugias/NotaPostoperatoria";

    public static string NotaDe(string folio) => $"{Nota}?folio={folio}";

    public const string Entrega = "/Cirugias/Entrega";

    public static string EntregaDe(string folio) => $"{Entrega}?folio={folio}";

    public static string VerificacionDe(string folio) => $"{Verificacion}?folio={folio}";

    public static string EquipoDe(string folio) => $"{Equipo}?folio={folio}";

    public static string CirugiaSeguraDe(string folio) => $"{CirugiaSegura}?folio={folio}";
}
