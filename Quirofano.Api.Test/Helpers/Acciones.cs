using System.Text.Json;
using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Test.BaseDatos;

namespace Quirofano.Api.Test.Helpers;

/// <summary>Una petición sobre una cirugía o una sala, con una cuenta que sí tiene permiso y un cuerpo válido.</summary>
/// <param name="Cuenta">Cuenta con permiso para la acción.</param>
/// <param name="Metodo">Método HTTP.</param>
/// <param name="Ruta">Ruta con {0} donde va el folio de la cirugía o la clave de la sala.</param>
/// <param name="Atributos">Atributos del cuerpo; null si la petición no lleva.</param>
public sealed record Accion(string Cuenta, HttpMethod Metodo, string Ruta, object? Atributos = null)
{
    public async Task<HttpResponseMessage> EnviarAsync(HttpClient cliente, string recurso)
    {
        using var peticion = new HttpRequestMessage(Metodo, string.Format(System.Globalization.CultureInfo.InvariantCulture, Ruta, recurso));
        if (Atributos is not null)
        {
            peticion.Content = ApiCliente.Json(JsonSerializer.Serialize(new { data = new { type = "qx", attributes = Atributos } }));
        }

        return await cliente.SendAsync(peticion);
    }
}

/// <summary>Las acciones de la API interna sobre una cirugía o una sala (QX-C.1 y QX-C.4).</summary>
public static class Acciones
{
    private const string Cirugia = "/api/interna/cirugias/{0}/";
    private const string Cuando = "2027-08-01T08:00:00";
    private const string Motivo = "DECISION_MEDICA";

    private static readonly Guid Cirujano = Guid.Parse(CasosComunesPrueba.CirujanoUuid);
    private static readonly Guid Anestesiologo = Guid.Parse(CasosComunesPrueba.AnestesiologoUuid);
    private static readonly Guid Circulante = Guid.Parse(CasosComunesPrueba.CirculanteUuid);

    public static readonly Dictionary<string, Accion> Todas = new()
    {
        ["ver-programacion"] = new(CuentasPrueba.ProgramacionJefe, HttpMethod.Get, Cirugia + "programacion"),
        ["reprogramar"] = new(CuentasPrueba.ProgramacionJefe, HttpMethod.Post, Cirugia + "reprogramacion",
            new { claveSala = CasosComunesPrueba.Sala, inicioProgramado = Cuando, motivo = Motivo }),
        ["suspender"] = new(CuentasPrueba.ProgramacionJefe, HttpMethod.Post, Cirugia + "suspension", new { motivo = Motivo }),
        ["cancelar"] = new(CuentasPrueba.ProgramacionJefe, HttpMethod.Post, Cirugia + "cancelacion", new { motivo = Motivo }),
        ["ver-equipo"] = new(CuentasPrueba.EquipoJefe, HttpMethod.Get, Cirugia + "equipo"),
        ["asignar-integrante"] = new(CuentasPrueba.EquipoJefe, HttpMethod.Post, Cirugia + "equipo",
            new { personalUuid = Guid.Parse("0193a5b0-0000-7000-8000-000000002909"), rol = RolesEquipo.Ayudante }),
        ["ver-verificacion"] = new(CuentasPrueba.EquipoJefe, HttpMethod.Get, Cirugia + "verificacion"),
        ["asignar-encargado"] = new(CuentasPrueba.EquipoJefe, HttpMethod.Put, Cirugia + "verificacion/encargado",
            new { personalUuid = TokenSeguridad.Personal(CuentasPrueba.VerificacionEnfermeria) }),
        ["verificar"] = new(CuentasPrueba.VerificacionEnfermeria, HttpMethod.Post, Cirugia + "verificacion",
            new { respuestas = Verificacion.Puntos.Select(punto => new { punto, cumplido = true }) }),
        ["ver-cirugia-segura"] = new(CuentasPrueba.Circulante, HttpMethod.Get, Cirugia + "cirugia-segura"),
        ["registrar-fase"] = new(CuentasPrueba.Circulante, HttpMethod.Post, Cirugia + "cirugia-segura/" + CirugiaSegura.Entrada,
            new { puntosConfirmados = CirugiaSegura.Puntos[CirugiaSegura.Entrada] }),
        ["registrar-conteo"] = new(CuentasPrueba.Circulante, HttpMethod.Put, Cirugia + "conteo",
            new { gasasEntregadas = 1, gasasContadas = 1, instrumentalEntregado = 1, instrumentalContado = 1, instrumentalNoUtilizado = 0 }),
        ["terminar"] = new(CuentasPrueba.Circulante, HttpMethod.Post, Cirugia + "terminacion"),
        ["ver-anestesia"] = new(CuentasPrueba.Anestesia, HttpMethod.Get, Cirugia + "anestesia"),
        ["registrar-anestesia"] = new(CuentasPrueba.Anestesia, HttpMethod.Post, Cirugia + "anestesia", new
        {
            tipoAnestesia = "GENERAL",
            clasificacionAsa = 2,
            horaInicio = "2026-12-10T00:00:00",
            horaFin = "2026-12-10T01:00:00",
            anestesiologoUuid = Anestesiologo,
            medicamentos = new[] { new { nombre = "Propofol", dosis = "100 mg", via = "INTRAVENOSA" } },
            eventos = Array.Empty<object>(),
        }),
        ["ver-consumos"] = new(CuentasPrueba.Consumos, HttpMethod.Get, Cirugia + "consumos"),
        ["registrar-consumo"] = new(CuentasPrueba.Consumos, HttpMethod.Post, Cirugia + "consumos",
            new { tipo = "MATERIAL", claveArticulo = "MAT-001", cantidad = 1, circulanteUuid = Circulante }),
        ["ver-nota"] = new(CuentasPrueba.Nota, HttpMethod.Get, Cirugia + "nota-postoperatoria"),
        ["registrar-nota"] = new(CuentasPrueba.Nota, HttpMethod.Post, Cirugia + "nota-postoperatoria", new
        {
            procedimientoRealizado = "Apendicectomía",
            hallazgos = "Apéndice inflamado",
            sangradoMl = 50,
            complicaciones = "Ninguna",
            piezasPatologia = Array.Empty<string>(),
            cirujanoUuid = Cirujano,
        }),
        ["ver-entrega"] = new(CuentasPrueba.Circulante, HttpMethod.Get, Cirugia + "entrega"),
        ["entregar"] = new(CuentasPrueba.Circulante, HttpMethod.Post, Cirugia + "entrega",
            new { tipoAnestesia = "GENERAL", indicacionesPostoperatorias = "Vigilar signos", entregadoPorUuid = Circulante }),
        ["ver-sangre"] = new(CuentasPrueba.Sangre, HttpMethod.Get, Cirugia + "sangre"),
        ["pedir-sangre"] = new(CuentasPrueba.Sangre, HttpMethod.Post, Cirugia + "sangre/adicionales",
            new { componente = "PLAQUETAS", unidades = 1 }),
        ["ver-estudios"] = new(CuentasPrueba.Imagen, HttpMethod.Get, Cirugia + "estudios-imagen"),
        ["confirmar-estudio"] = new(CuentasPrueba.Imagen, HttpMethod.Get, Cirugia + "estudios-imagen/IMG-001"),
        ["pedir-imagen"] = new(CuentasPrueba.Imagen, HttpMethod.Post, Cirugia + "estudios-imagen",
            new { estudio = EstudiosImagen.Fluoroscopia, indicaciones = "Control", cirujanoUuid = Cirujano }),
        ["pedir-medicamentos"] = new(CuentasPrueba.Medicamentos, HttpMethod.Post, Cirugia + "medicamentos", new
        {
            anestesiologoUuid = Anestesiologo,
            medicamentos = new[] { new { claveMedicamento = "MED-001", dosis = "1 g", viaAdministracion = "INTRAVENOSA", cantidad = 1 } },
        }),
        ["registrar-incidencia"] = new(CuentasPrueba.Cirujano, HttpMethod.Post, Cirugia + "incidencias",
            new { tipo = "OTRA", descripcion = "Algo pasó", fechaHora = "2026-12-10T01:00:00", autorUuid = Cirujano }),
        ["cambiar-estado-sala"] = new(CuentasPrueba.SalasJefe, HttpMethod.Patch, "/api/interna/salas/{0}/estado",
            new { estado = "DISPONIBLE" }),
        ["consultar-acceso-sala"] = new(CuentasPrueba.SalasJefe, HttpMethod.Get,
            "/api/interna/salas/{0}/accesos/" + CasosComunesPrueba.CirujanoUuid),
        ["programar-en-sala"] = new(CuentasPrueba.Cirujano, HttpMethod.Post,
            $"/api/interna/solicitudes-cirugia/{CasosComunesPrueba.SolicitudPendiente}/programacion",
            new { claveSala = "SALA-NADA", inicioProgramado = Cuando }),
        ["reprogramar-en-sala"] = new(CuentasPrueba.ProgramacionJefe, HttpMethod.Post,
            $"/api/interna/cirugias/{CasosComunesPrueba.Programada}/reprogramacion",
            new { claveSala = "SALA-NADA", inicioProgramado = Cuando, motivo = Motivo }),
    };
}
