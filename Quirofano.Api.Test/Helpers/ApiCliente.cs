using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Test.BaseDatos;

namespace Quirofano.Api.Test.Helpers;

public static class ApiCliente
{
    private const string TipoJson = "application/json";

    public static Task<HttpResponseMessage> PedirTokenAsync(HttpClient cliente, string clientId, string clientSecret) =>
        cliente.PostAsync(Rutas.Token, new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["client_id"] = clientId,
            ["client_secret"] = clientSecret,
        }));

    /// <summary>Cliente con el token de la cuenta en el encabezado Authorization.</summary>
    public static async Task<HttpClient> CrearConTokenAsync(
        WebApplicationFactory<Program> factory, string clientId, string clientSecret)
    {
        var cliente = factory.CreateClient();
        using var respuesta = await PedirTokenAsync(cliente, clientId, clientSecret);
        using var json = JsonDocument.Parse(await respuesta.Content.ReadAsStringAsync());
        var token = json.RootElement.GetProperty("data").GetProperty("attributes").GetProperty("accessToken").GetString();
        cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(TiposRespuesta.Bearer, token);
        return cliente;
    }

    /// <summary>Cliente con un token como el que Seguridad le daría a esa cuenta.</summary>
    public static Task<HttpClient> CrearConTokenAsync(WebApplicationFactory<Program> factory, string clientId)
    {
        var cliente = factory.CreateClient();
        cliente.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue(TiposRespuesta.Bearer, GetToken(clientId, factory.Services.GetRequiredService<TimeProvider>()));
        return Task.FromResult(cliente);
    }

    /// <summary>
    /// Emitido a la hora que tenga la API de pruebas. Las personas llevan personalUuid; las
    /// cuentas de servicio, no.
    /// </summary>
    public static string GetToken(string cuenta, TimeProvider reloj)
    {
        var (rol, modulo) = CuentasPrueba.Roles[cuenta];
        return new TokenSeguridad
        {
            Sujeto = cuenta,
            Rol = rol,
            Modulo = modulo,
            EmitidoHaceSegundos = (int)(Reloj.Inicio - reloj.GetUtcNow()).TotalSeconds,
            PersonalUuid = rol == Domain.Constantes.Roles.Servicio ? null : TokenSeguridad.Personal(cuenta),
        }.Firmar();
    }

    /// <summary>Cuerpo JSON tal cual, para probar también cuerpos mal formados.</summary>
    public static StringContent Json(string cuerpo) => new(cuerpo, Encoding.UTF8, TipoJson);

    /// <summary>"clave|nombre|tipo|estado" en el formato { "data": { "type", "attributes" } }.</summary>
    public static StringContent CuerpoSala(string sala)
    {
        var partes = sala.Split('|');
        return Json(JsonSerializer.Serialize(new
        {
            data = new
            {
                type = TiposRespuesta.Sala,
                attributes = new { claveSala = partes[0], nombre = partes[1], tipo = partes[2], estado = partes[3] },
            },
        }));
    }

    public static StringContent CuerpoEstado(string estado) =>
        Json(JsonSerializer.Serialize(new { data = new { type = TiposRespuesta.Sala, attributes = new { estado } } }));

    public static Task<HttpResponseMessage> CambiarEstadoAsync(HttpClient cliente, string claveSala, string estado) =>
        cliente.PatchAsync(Rutas.EstadoSala(claveSala), CuerpoEstado(estado));

    /// <summary>Atributos de la respuesta { "data": { "type", "attributes" } }, ya clonados.</summary>
    public static async Task<JsonElement> AtributosAsync(HttpResponseMessage respuesta, string tipoEsperado)
    {
        using var json = JsonDocument.Parse(await respuesta.Content.ReadAsStringAsync());
        var datos = json.RootElement.GetProperty("data");
        Assert.Equal(tipoEsperado, datos.GetProperty("type").GetString());
        return datos.GetProperty("attributes").Clone();
    }

    /// <summary>Las salas guardadas, por clave: "nombre|tipo|estado".</summary>
    public static async Task<Dictionary<string, string>> ConsultarSalasAsync(HttpClient cliente)
    {
        using var respuesta = await cliente.GetAsync(Rutas.Salas);
        var salas = await AtributosAsync(respuesta, TiposRespuesta.Salas);
        return salas.EnumerateArray().ToDictionary(
            sala => sala.GetProperty("claveSala").GetString()!,
            sala => $"{sala.GetProperty("nombre").GetString()}|{sala.GetProperty("tipo").GetString()}|{sala.GetProperty("estado").GetString()}");
    }

    /// <summary>Las solicitudes pendientes, por folio, que ve el jefe de quirófano.</summary>
    public static async Task<Dictionary<string, JsonElement>> ConsultarPendientesAsync(WebApplicationFactory<Program> factory)
    {
        using var jefe = await CrearConTokenAsync(factory, CuentasPrueba.SalasJefe);
        using var respuesta = await jefe.GetAsync(Rutas.SolicitudesInterna);
        Assert.Equal(System.Net.HttpStatusCode.OK, respuesta.StatusCode);
        var pendientes = await AtributosAsync(respuesta, TiposRespuesta.SolicitudesCirugia);
        return pendientes.EnumerateArray().ToDictionary(solicitud => solicitud.GetProperty("folioSolicitud").GetString()!);
    }

    /// <summary>Cuántas solicitudes pendientes tiene el paciente.</summary>
    public static async Task<int> ContarPendientesAsync(WebApplicationFactory<Program> factory, string paciente) =>
        (await ConsultarPendientesAsync(factory)).Values.Count(solicitud => solicitud.GetProperty("pacienteUuid").GetString() == paciente);

    /// <summary>Cuerpo de la programación; inicio va tal cual en el JSON (null, una cadena o una fecha con zona).</summary>
    public static StringContent CuerpoProgramacion(string? claveSala, string? inicio) => Json(
        "{\"data\":{\"type\":\"cirugia\",\"attributes\":{\"claveSala\":" + JsonSerializer.Serialize(claveSala)
        + ",\"inicioProgramado\":" + JsonSerializer.Serialize(inicio) + "}}}");

    /// <summary>Cuerpo de la verificación: todos los puntos contestados, cumplidos salvo los de noCumplidos (separados por comas).</summary>
    public static StringContent CuerpoVerificacion(string noCumplidos)
    {
        var fallidos = noCumplidos.Split(',', StringSplitOptions.RemoveEmptyEntries).ToList();
        var respuestas = Verificacion.Puntos.ConvertAll(punto => new { punto, cumplido = !fallidos.Contains(punto) });
        return Json(JsonSerializer.Serialize(new { data = new { type = TiposRespuesta.VerificacionPreoperatoria, attributes = new { respuestas } } }));
    }

    /// <summary>Cuerpo del consumo con los atributos tal cual.</summary>
    public static StringContent CuerpoConsumo(object atributos) =>
        Json(JsonSerializer.Serialize(new { data = new { type = TiposRespuesta.Consumo, attributes = atributos } }));

    /// <summary>Cuerpo del pedido de estudio de imagen con los atributos tal cual.</summary>
    public static StringContent CuerpoEstudioImagen(object atributos) =>
        Json(JsonSerializer.Serialize(new { data = new { type = TiposRespuesta.EstudioImagen, attributes = atributos } }));

    /// <summary>Cuerpo del pedido urgente de sangre con los atributos tal cual.</summary>
    public static StringContent CuerpoSangre(object atributos) =>
        Json(JsonSerializer.Serialize(new { data = new { type = TiposRespuesta.PedidoSangre, attributes = atributos } }));

    /// <summary>Cuerpo de la reprogramación, la suspensión o la cancelación con los atributos tal cual.</summary>
    public static StringContent CuerpoProgramacion(object atributos) =>
        Json(JsonSerializer.Serialize(new { data = new { type = TiposRespuesta.ProgramacionCirugia, attributes = atributos } }));

    /// <summary>Cuerpo de la nota postoperatoria con los atributos tal cual.</summary>
    public static StringContent CuerpoNota(object atributos) =>
        Json(JsonSerializer.Serialize(new { data = new { type = TiposRespuesta.NotaPostoperatoria, attributes = atributos } }));

    /// <summary>Cuerpo del registro anestésico con los atributos tal cual.</summary>
    public static StringContent CuerpoAnestesia(object atributos) =>
        Json(JsonSerializer.Serialize(new { data = new { type = TiposRespuesta.RegistroAnestesico, attributes = atributos } }));

    /// <summary>Cuerpo de la entrega a Piso; los valores van tal cual en el JSON.</summary>
    public static StringContent CuerpoEntrega(string? tipoAnestesia, string? indicaciones, string? entregadoPorUuid) =>
        Json(JsonSerializer.Serialize(new
        {
            data = new
            {
                type = TiposRespuesta.EntregaRecuperacion,
                attributes = new { tipoAnestesia, indicacionesPostoperatorias = indicaciones, entregadoPorUuid },
            },
        }));

    public static StringContent CuerpoEncargado(string? personalUuid) =>
        Json(JsonSerializer.Serialize(new { data = new { type = TiposRespuesta.EncargadoVerificacion, attributes = new { personalUuid } } }));

    /// <summary>La verificación de la cirugía como la ve el jefe.</summary>
    public static async Task<JsonElement> VerificacionAsync(WebApplicationFactory<Program> factory, string folioCirugia)
    {
        using var cliente = await CrearConTokenAsync(factory, CuentasPrueba.EquipoJefe);
        using var respuesta = await cliente.GetAsync(Rutas.Verificacion(folioCirugia));
        Assert.Equal(System.Net.HttpStatusCode.OK, respuesta.StatusCode);
        return await AtributosAsync(respuesta, TiposRespuesta.VerificacionPreoperatoria);
    }

    /// <summary>Cuerpo de la asignación al equipo; los valores van tal cual en el JSON.</summary>
    public static StringContent CuerpoIntegrante(string? personalUuid, string? rol) => Json(
        "{\"data\":{\"type\":\"integranteEquipo\",\"attributes\":{\"personalUuid\":" + JsonSerializer.Serialize(personalUuid)
        + ",\"rol\":" + JsonSerializer.Serialize(rol) + "}}}");

    /// <summary>El equipo de la cirugía, como "personalUuid|rol" en el orden en que se asignó.</summary>
    public static async Task<List<string>> EquipoAsync(WebApplicationFactory<Program> factory, string folioCirugia)
    {
        using var cliente = await CrearConTokenAsync(factory, CuentasPrueba.EquipoJefe);
        using var respuesta = await cliente.GetAsync(Rutas.Equipo(folioCirugia));
        Assert.Equal(System.Net.HttpStatusCode.OK, respuesta.StatusCode);
        var equipo = await AtributosAsync(respuesta, TiposRespuesta.EquipoQuirurgico);
        return equipo.EnumerateArray()
            .Select(integrante => $"{integrante.GetProperty("personalUuid").GetString()}|{integrante.GetProperty("rol").GetString()}")
            .ToList();
    }

    /// <summary>Cuerpo de una fase de cirugía segura con los puntos confirmados.</summary>
    public static StringContent CuerpoFase(List<string>? puntos) =>
        Json(JsonSerializer.Serialize(new { data = new { type = TiposRespuesta.FaseCirugiaSegura, attributes = new { puntosConfirmados = puntos } } }));

    /// <summary>Cuerpo del conteo: "gasasEntregadas|gasasContadas|instrumentalEntregado|instrumentalContado|instrumentalNoUtilizado".</summary>
    public static StringContent CuerpoConteo(string conteo)
    {
        var cantidades = conteo.Split('|').Select(int.Parse).ToList();
        return Json(JsonSerializer.Serialize(new
        {
            data = new
            {
                type = TiposRespuesta.ConteoQuirurgico,
                attributes = new
                {
                    gasasEntregadas = cantidades[0],
                    gasasContadas = cantidades[1],
                    instrumentalEntregado = cantidades[2],
                    instrumentalContado = cantidades[3],
                    instrumentalNoUtilizado = cantidades[4],
                },
            },
        }));
    }

    /// <summary>La lista de cirugía segura de la cirugía, como la ve la circulante.</summary>
    public static async Task<JsonElement> CirugiaSeguraAsync(WebApplicationFactory<Program> factory, string folioCirugia)
    {
        using var cliente = await CrearConTokenAsync(factory, CuentasPrueba.Circulante);
        using var respuesta = await cliente.GetAsync(Rutas.CirugiaSegura(folioCirugia));
        Assert.Equal(System.Net.HttpStatusCode.OK, respuesta.StatusCode);
        return await AtributosAsync(respuesta, TiposRespuesta.CirugiaSegura);
    }

    /// <summary>Las fases ya registradas de la cirugía, en orden.</summary>
    public static async Task<List<string>> FasesRegistradasAsync(WebApplicationFactory<Program> factory, string folioCirugia) =>
        (await CirugiaSeguraAsync(factory, folioCirugia)).GetProperty("fases").EnumerateArray()
            .Where(fase => fase.GetProperty("registrada").GetBoolean())
            .Select(fase => fase.GetProperty("fase").GetString()!)
            .ToList();

    /// <summary>El estado de la solicitud como lo ve el módulo de origen (REC-001).</summary>
    public static async Task<JsonElement> EstadoSolicitudAsync(WebApplicationFactory<Program> factory, string cuenta, string folio)
    {
        using var cliente = await CrearConTokenAsync(factory, cuenta);
        using var respuesta = await cliente.GetAsync(Rutas.EstadoSolicitud(folio));
        Assert.Equal(System.Net.HttpStatusCode.OK, respuesta.StatusCode);
        return await AtributosAsync(respuesta, TiposRespuesta.SolicitudCirugia);
    }
}
