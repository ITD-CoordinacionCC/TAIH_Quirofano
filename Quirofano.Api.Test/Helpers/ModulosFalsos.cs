using System.Collections.Concurrent;
using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Quirofano.Api.Test.Helpers;

/// <summary>
/// Banco de Sangre, Piso, Trabajo Social, Expediente, Imagenología y Almacén falsos para las pruebas (CLAUDE.md, sección
/// 15): nunca se llama a otro módulo ni a un simulador. Responden según el contrato acordado
/// (ENV-001 a ENV-009, ENV-012 y ENV-014 a ENV-017), validan el token de servicio de Quirófano y guardan lo que reciben para
/// revisarlo en la prueba. Ciertos pacientes y personas provocan las fallas, como en los simuladores. Quirofano.Web.Test
/// enlaza este mismo archivo.
/// </summary>
public static class ModulosFalsos
{
    public const string LlaveServicio = "llave-de-servicio-solo-para-las-pruebas-0123456789";

    /// <summary>Llave común falsa, solo de las pruebas.</summary>
    public const string LlaveComun = "llave-comun-de-prueba-solo-para-las-pruebas-012345";
    public const string PacienteHospitalizado = "00000000-0000-0000-0000-000000000409";
    public const string PacienteBancoCaido = "00000000-0000-0000-0000-000000000503";
    public const string PacienteBancoSinConexion = "00000000-0000-0000-0000-000000000504";
    public const string PacienteBancoTiempoAgotado = "00000000-0000-0000-0000-000000000505";
    public const string PacienteBancoRespuestaInvalida = "00000000-0000-0000-0000-000000000506";
    public const string PacientePisoCaido = "00000000-0000-0000-0000-000000000513";
    public const string PacientePisoSinFolio = "00000000-0000-0000-0000-000000000514";

    public const string PersonalNoExiste = "00000000-0000-0000-0000-000000000404";
    public const string PersonalInactivo = "00000000-0000-0000-0000-000000000100";
    public const string PersonalTrabajoSocialCaido = "00000000-0000-0000-0000-000000000523";
    public const string PersonalTrabajoSocialSinConexion = "00000000-0000-0000-0000-000000000524";
    public const string PersonalRespuestaInvalida = "00000000-0000-0000-0000-000000000526";

    /// <summary>Pacientes de la verificación preoperatoria (QX-06) que provocan cada respuesta.</summary>
    public const string PacienteSinIdentidad = "00000000-0000-0000-0000-000000000614";
    public const string PacienteIdentidadCaida = "00000000-0000-0000-0000-000000000613";
    public const string PacienteSinExpediente = "00000000-0000-0000-0000-000000000624";
    public const string PacienteExpedienteCaido = "00000000-0000-0000-0000-000000000623";
    public const string PacienteSinGrupo = "00000000-0000-0000-0000-000000000625";

    /// <summary>Expediente le da B negativo, y Banco de Sangre tiene 0 unidades de ese grupo.</summary>
    public const string PacienteGrupoSinSangre = "00000000-0000-0000-0000-000000000626";

    /// <summary>Expediente le da AB negativo, y Banco de Sangre responde 503 para ese grupo.</summary>
    public const string PacienteDisponibilidadCaida = "00000000-0000-0000-0000-000000000633";

    public const string NombrePaciente = "Paciente de prueba";

    /// <summary>Folios de Banco de Sangre que provocan cada respuesta a la cancelación (ENV-007).</summary>
    public const string FolioSangreCaido = "SOL-T-CAIDO";
    public const string FolioSangreEntregada = "SOL-T-ENTREGADA";

    private const string ClienteBancoSangre = "IBancoSangreCliente";
    private const string ClienteExpediente = "IExpedienteCliente";
    private const string ClienteImagenologia = "IImagenologiaCliente";
    private const string ClienteAlmacen = "IAlmacenCliente";
    private const string ClienteFarmacia = "IFarmaciaCliente";

    /// <summary>ENV-010: según el primer medicamento, Farmacia falla de una de estas formas o ya tenía el pedido.</summary>
    public const string MedicamentoFarmaciaCaida = "FAR-T-CAIDA";
    public const string MedicamentoSinFolio = "FAR-T-SIN-FOLIO";
    public const string MedicamentoRespuestaIlegible = "FAR-T-ILEGIBLE";
    public const string MedicamentoRepetido = "FAR-T-REPETIDO";

    /// <summary>Los pedidos que recibió Farmacia, por pacienteUuid (ENV-010).</summary>
    public static ConcurrentDictionary<string, JsonElement> DespachosFarmacia { get; } = new();

    /// <summary>ENV-012: Almacén responde 404 a este artículo, y 503 al segundo.</summary>
    public const string ArticuloNoExiste = "ALM-NO-EXISTE";
    public const string ArticuloAlmacenCaido = "ALM-T-CAIDO";

    /// <summary>ENV-013: el catálogo de Almacén responde 200 sin tipo a este artículo.</summary>
    public const string ArticuloSinTipo = "ALM-T-SIN-TIPO";

    /// <summary>ENV-009: Banco de Sangre responde 404 (la unidad no es de la entrega) y 503.</summary>
    public const string EntregaAjena = "ENT-T-AJENA";
    public const string EntregaBancoCaido = "ENT-T-CAIDA";

    /// <summary>Las requisiciones que recibió Almacén, por solicitanteUuid (ENV-011).</summary>
    public static ConcurrentDictionary<string, JsonElement> RequisicionesAlmacen { get; } = new();

    /// <summary>Los consumos que recibió Almacén, por claveOrigen (ENV-012).</summary>
    public static ConcurrentDictionary<string, JsonElement> ConsumosAlmacen { get; } = new();

    /// <summary>Los destinos de unidades que recibió Banco de Sangre, por unidadUid (ENV-009).</summary>
    public static ConcurrentDictionary<string, List<JsonElement>> DestinosSangre { get; } = new();

    /// <summary>Paciente cuya cirugía no logra pedir estudios: Imagenología responde 503 (ENV-016).</summary>
    public const string PacienteImagenologiaCaida = "00000000-0000-0000-0000-000000001223";

    /// <summary>ENV-017: Imagenología tiene una fluoroscopía con este prefijo de folio.</summary>
    public const string FolioImagenFluoroscopia = "IMG-T-FLUORO";

    /// <summary>ENV-017: Imagenología tiene una radiografía portátil con este prefijo de folio.</summary>
    public const string FolioImagenRadiografia = "IMG-T-RX";

    public const string FolioImagenCaida = "IMG-T-CAIDA";

    /// <summary>Lo que Imagenología respondió como fechaActualizacion (ENV-017).</summary>
    public const string FechaImagenologia = "2026-12-10T01:30:00";

    /// <summary>Las solicitudes que recibió Imagenología, por claveOrigen (ENV-016).</summary>
    public static ConcurrentDictionary<string, JsonElement> SolicitudesImagen { get; } = new();
    private const string ClienteTrabajoSocial = "ITrabajoSocialCliente";
    private const string ClientePiso = "IPisoCliente";

    /// <summary>Los pedidos urgentes que recibió Banco de Sangre, por folio de la reserva (ENV-008).</summary>
    public static ConcurrentDictionary<string, List<JsonElement>> PedidosAdicionales { get; } = new();

    /// <summary>Las cancelaciones que recibió Banco de Sangre, por folio (ENV-007).</summary>
    public static ConcurrentDictionary<string, List<JsonElement>> CancelacionesSangre { get; } = new();

    /// <summary>Lo que recibió Banco de Sangre, por uidPaciente.</summary>
    public static ConcurrentDictionary<string, JsonElement> PedidosSangre { get; } = new();

    /// <summary>Los atributos que recibió Piso, por pacienteUuid.</summary>
    public static ConcurrentDictionary<string, JsonElement> PedidosCama { get; } = new();

    /// <summary>Entregas que recibió Piso (ENV-015), por folioReferencia (el folio de la cirugía).</summary>
    public static ConcurrentDictionary<string, List<JsonElement>> Ingresos { get; } = new();

    /// <summary>Reservas de cama con las que Piso rechaza la entrega (ENV-015).</summary>
    public const string ReservaNoExiste = "PH-RC-NO-EXISTE";
    public const string ReservaRechazada = "PH-RC-RECHAZADA";

    /// <summary>Documentos que recibió Expediente (ENV-002), por folioReferencia.</summary>
    public static ConcurrentDictionary<string, List<JsonElement>> Documentos { get; } = new();

    /// <summary>Paciente cuyos documentos Expediente no recibe (503).</summary>
    public const string PacienteDocumentoCaido = "00000000-0000-0000-0000-000000000823";

    /// <summary>Paciente cuya entrega Piso no recibe (503).</summary>
    public const string PacienteEntregaCaida = "00000000-0000-0000-0000-000000001313";

    /// <summary>Las consultas de disponibilidad que recibió Banco de Sangre, con su query string.</summary>
    public static ConcurrentDictionary<string, int> ConsultasDisponibilidad { get; } = new();

    /// <summary>Las personas que Quirófano consultó en Trabajo Social.</summary>
    public static ConcurrentDictionary<string, int> ConsultasPersonal { get; } = new();

    /// <summary>El nombre que Trabajo Social da a cada persona activa.</summary>
    public static string NombrePersona(string personalUuid) => $"Persona de prueba {personalUuid[^4..]}";

    public static void Configurar(IWebHostBuilder builder)
    {
        builder.UseSetting("TokenServicio:Llave", LlaveServicio);
        builder.UseSetting("Modulos:BancoSangre:Url", "http://banco-sangre.pruebas");
        builder.UseSetting("Modulos:Piso:Url", "http://piso.pruebas");
        builder.UseSetting("Modulos:TrabajoSocial:Url", "http://trabajo-social.pruebas");
        builder.UseSetting("Modulos:Expediente:Url", "http://expediente.pruebas");
        builder.UseSetting("Modulos:Imagenologia:Url", "http://imagenologia.pruebas");
        builder.UseSetting("Modulos:Almacen:Url", "http://almacen.pruebas");
        builder.UseSetting("Modulos:Farmacia:Url", "http://farmacia.pruebas");
        builder.ConfigureTestServices(servicios =>
        {
            servicios.Configure<HttpClientFactoryOptions>(ClienteBancoSangre, opciones =>
                opciones.HttpMessageHandlerBuilderActions.Add(b => b.PrimaryHandler = new BancoSangreFalso()));
            servicios.Configure<HttpClientFactoryOptions>(ClientePiso, opciones =>
                opciones.HttpMessageHandlerBuilderActions.Add(b => b.PrimaryHandler = new PisoFalso()));
            servicios.Configure<HttpClientFactoryOptions>(ClienteExpediente, opciones =>
                opciones.HttpMessageHandlerBuilderActions.Add(b => b.PrimaryHandler = new ExpedienteFalso()));
            servicios.Configure<HttpClientFactoryOptions>(ClienteTrabajoSocial, opciones =>
                opciones.HttpMessageHandlerBuilderActions.Add(b => b.PrimaryHandler = new TrabajoSocialFalso()));
            servicios.Configure<HttpClientFactoryOptions>(ClienteImagenologia, opciones =>
                opciones.HttpMessageHandlerBuilderActions.Add(b => b.PrimaryHandler = new ImagenologiaFalso()));
            servicios.Configure<HttpClientFactoryOptions>(ClienteAlmacen, opciones =>
                opciones.HttpMessageHandlerBuilderActions.Add(b => b.PrimaryHandler = new AlmacenFalso()));
            servicios.Configure<HttpClientFactoryOptions>(ClienteFarmacia, opciones =>
                opciones.HttpMessageHandlerBuilderActions.Add(b => b.PrimaryHandler = new FarmaciaFalsa()));
        });
    }

    /// <summary>
    /// El token de servicio de Quirófano: con su llave y emisor hospital-quirofano o, para los módulos
    /// que la aceptan, con la llave común y emisor hospital-seguridad.
    /// </summary>
    private static async Task<bool> TokenValidoAsync(HttpRequestMessage peticion) =>
        peticion.Headers.Authorization is { Scheme: "Bearer", Parameter: { } token }
        && (await TokenDeQuirofanoAsync(token, "hospital-quirofano", LlaveServicio)
            || await TokenDeQuirofanoAsync(token, "hospital-seguridad", LlaveComun));

    /// <summary>Firmado con esa llave y ese emisor, audiencia hospital-api, modulo QX y rol SERVICIO.</summary>
    public static async Task<bool> TokenDeQuirofanoAsync(string token, string emisor, string llave)
    {
        var validacion = await new JsonWebTokenHandler().ValidateTokenAsync(token, new TokenValidationParameters
        {
            ValidIssuer = emisor,
            ValidAudience = "hospital-api",
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(llave)),
            ValidateLifetime = false,
        });
        return validacion.IsValid
            && validacion.Claims.TryGetValue("modulo", out var modulo) && Equals(modulo, "QX")
            && validacion.Claims.TryGetValue("rol", out var rol) && Equals(rol, "SERVICIO");
    }

    private static HttpResponseMessage Json(HttpStatusCode status, string cuerpo) =>
        new(status) { Content = new StringContent(cuerpo, Encoding.UTF8, "application/json") };

    private static bool Texto(JsonElement json, string campo) =>
        json.TryGetProperty(campo, out var valor) && valor.ValueKind == JsonValueKind.String && valor.GetString()!.Length > 0;

    /// <summary>ENV-005 a ENV-007: JSON sin "data".</summary>
    private sealed class BancoSangreFalso : HttpMessageHandler
    {
        private static readonly List<string> Componentes = ["ERITROCITOS", "PLASMA_FRESCO_CONGELADO", "PLAQUETAS", "CRIOPRECIPITADO"];
        private static readonly List<string> Prioridades = ["NORMAL", "URGENTE"];
        private const string RutaCancelacion = "/cancelacion";
        private const string RutaAdicionales = "/adicionales";
        private const string RutaDestinos = "/destinos";

        /// <summary>ENV-009: POST api/v1/entregas/{folioEntrega}/unidades/{unidadUid}/destinos.</summary>
        private static async Task<HttpResponseMessage> DestinoAsync(HttpRequestMessage request, CancellationToken cancelacion)
        {
            var partes = request.RequestUri!.AbsolutePath.Split('/');
            var (folioEntrega, unidad) = (Uri.UnescapeDataString(partes[^4]), partes[^2]);
            var cuerpo = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(cancelacion)).RootElement.Clone();
            DestinosSangre.AddOrUpdate(unidad, [cuerpo], (_, previos) => [.. previos, cuerpo]);
            var valido = Texto(cuerpo, "idOperacionOrigen")
                && cuerpo.GetProperty("destino").GetString() == "TRANSFUNDIDA"
                && cuerpo.GetProperty("informadoEn").GetString()!.EndsWith('Z');
            return (folioEntrega, valido) switch
            {
                (EntregaBancoCaido, _) => Json(HttpStatusCode.ServiceUnavailable, """{"errors":[]}"""),
                (EntregaAjena, _) => Json(HttpStatusCode.NotFound, """{"errors":[]}"""),
                (_, false) => Json(HttpStatusCode.BadRequest, """{"errors":[]}"""),
                _ => Json(HttpStatusCode.Created, $$"""{"folioEntrega":"{{folioEntrega}}","unidadUid":"{{unidad}}","destino":"TRANSFUNDIDA"}"""),
            };
        }

        /// <summary>ENV-008: POST api/v1/solicitudes/{folio}/adicionales; el adicional tiene su propio folio.</summary>
        private static async Task<HttpResponseMessage> AdicionalAsync(HttpRequestMessage request, CancellationToken cancelacion)
        {
            var ruta = request.RequestUri!.AbsolutePath;
            var folio = ruta["/api/v1/solicitudes/".Length..^RutaAdicionales.Length];
            var cuerpo = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(cancelacion)).RootElement.Clone();
            PedidosAdicionales.AddOrUpdate(folio, [cuerpo], (_, previos) => [.. previos, cuerpo]);
            var valido = Texto(cuerpo, "uidSolicitudOrigen")
                && Componentes.Contains(cuerpo.GetProperty("componente").GetString()!)
                && cuerpo.GetProperty("cantidad").GetInt32() > 0
                && cuerpo.GetProperty("prioridad").GetString() == "URGENTE";
            return (folio, valido) switch
            {
                (FolioSangreCaido, _) => Json(HttpStatusCode.ServiceUnavailable, """{"errors":[]}"""),
                (_, false) => Json(HttpStatusCode.BadRequest, """{"errors":[]}"""),
                _ => Json(HttpStatusCode.Created, $$"""{"folio":"SOL-ADIC-{{cuerpo.GetProperty("uidSolicitudOrigen").GetString()}}","estado":"recibida"}"""),
            };
        }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            if (!await TokenValidoAsync(request))
            {
                return Json(HttpStatusCode.Unauthorized, """{"errors":[]}""");
            }

            if (request.Method == HttpMethod.Get && request.RequestUri!.AbsolutePath == "/api/v1/disponibilidad")
            {
                return Disponibilidad(request.RequestUri.Query.TrimStart('?'));
            }

            if (request.Method == HttpMethod.Post && request.RequestUri!.AbsolutePath.EndsWith(RutaDestinos, StringComparison.Ordinal))
            {
                return await DestinoAsync(request, cancellationToken);
            }

            if (request.Method == HttpMethod.Post && request.RequestUri!.AbsolutePath.EndsWith(RutaAdicionales, StringComparison.Ordinal))
            {
                return await AdicionalAsync(request, cancellationToken);
            }

            if (request.Method == HttpMethod.Post && request.RequestUri!.AbsolutePath.EndsWith(RutaCancelacion, StringComparison.Ordinal))
            {
                return await CancelacionAsync(request, cancellationToken);
            }

            if (request.RequestUri!.AbsolutePath != "/api/v1/solicitudes")
            {
                return Json(HttpStatusCode.Unauthorized, """{"errors":[]}""");
            }

            var cuerpo = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(cancellationToken)).RootElement.Clone();
            var paciente = cuerpo.GetProperty("uidPaciente").GetString()!;
            PedidosSangre[paciente] = cuerpo;
            return paciente switch
            {
                PacienteBancoCaido => Json(HttpStatusCode.ServiceUnavailable, """{"errors":[]}"""),
                PacienteBancoSinConexion => throw new HttpRequestException("Banco de Sangre no responde."),
                PacienteBancoTiempoAgotado => throw new TaskCanceledException("Tiempo agotado."),
                PacienteBancoRespuestaInvalida => Json(HttpStatusCode.Created, "<html>"),
                _ when !Valido(cuerpo) => Json(HttpStatusCode.BadRequest, """{"errors":[]}"""),
                _ => Json(HttpStatusCode.Created, $$"""{"folio":"SOL-{{cuerpo.GetProperty("uidSolicitudOrigen").GetString()}}","estado":"recibida"}"""),
            };
        }

        /// <summary>ENV-007: POST api/v1/solicitudes/{folio}/cancelacion; 409 si ya se entregó completa.</summary>
        private static async Task<HttpResponseMessage> CancelacionAsync(HttpRequestMessage request, CancellationToken cancelacion)
        {
            var ruta = request.RequestUri!.AbsolutePath;
            var folio = ruta["/api/v1/solicitudes/".Length..^RutaCancelacion.Length];
            var cuerpo = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(cancelacion)).RootElement.Clone();
            CancelacionesSangre.AddOrUpdate(folio, [cuerpo], (_, previas) => [.. previas, cuerpo]);
            return folio switch
            {
                FolioSangreCaido => Json(HttpStatusCode.ServiceUnavailable, """{"errors":[]}"""),
                FolioSangreEntregada => Json(HttpStatusCode.Conflict, """{"errors":[]}"""),
                _ when !Texto(cuerpo, "uidCancelacionOrigen") || !Texto(cuerpo, "motivo") => Json(HttpStatusCode.BadRequest, """{"errors":[]}"""),
                _ => Json(HttpStatusCode.OK, $$"""{"folio":"{{folio}}","estado":"cancelada"}"""),
            };
        }

        /// <summary>ENV-005: GET api/v1/disponibilidad?componente=...&amp;grupo=...&amp;rh=...</summary>
        private static HttpResponseMessage Disponibilidad(string consulta)
        {
            ConsultasDisponibilidad.AddOrUpdate(consulta, 1, (_, veces) => veces + 1);
            return consulta switch
            {
                _ when !Componentes.Exists(c => consulta.StartsWith($"componente={c}", StringComparison.Ordinal)) =>
                    Json(HttpStatusCode.BadRequest, """{"errors":[]}"""),
                _ when consulta.EndsWith("grupo=AB&rh=NEGATIVO", StringComparison.Ordinal) =>
                    Json(HttpStatusCode.ServiceUnavailable, """{"errors":[]}"""),
                _ when consulta.EndsWith("grupo=B&rh=NEGATIVO", StringComparison.Ordinal) =>
                    Json(HttpStatusCode.OK, """{"disponibles":0,"consultadoEn":"2026-12-10T08:00:00Z"}"""),
                _ => Json(HttpStatusCode.OK, """{"disponibles":6,"consultadoEn":"2026-12-10T08:00:00Z"}"""),
            };
        }

        private static bool Valido(JsonElement cuerpo) =>
            Texto(cuerpo, "uidSolicitudOrigen")
            && Componentes.Contains(cuerpo.GetProperty("componente").GetString()!)
            && cuerpo.GetProperty("cantidad").GetInt32() > 0
            && Prioridades.Contains(cuerpo.GetProperty("prioridad").GetString()!);
    }

    /// <summary>ENV-004: GET api/personal/{personalUuid}, en { data: { type, attributes } }.</summary>
    private sealed class TrabajoSocialFalso : HttpMessageHandler
    {
        private const string Ruta = "/api/personal/";
        private const string RutaPacientes = "/api/pacientes/";
        private const string RutaIdentidad = "/identidad-consentimiento";

        /// <summary>ENV-003: consentimientos siempre vacío, porque no son de Trabajo Social.</summary>
        private static HttpResponseMessage Identidad(string paciente) => paciente switch
        {
            PacienteSinIdentidad => Json(HttpStatusCode.NotFound, """{"errors":["El paciente no existe."]}"""),
            PacienteIdentidadCaida => Json(HttpStatusCode.ServiceUnavailable, """{"errors":["No disponible."]}"""),
            _ => Json(HttpStatusCode.OK, JsonSerializer.Serialize(new
            {
                data = new
                {
                    type = "identidadConsentimiento",
                    attributes = new { pacienteUuid = paciente, nombreCompleto = NombrePaciente, curp = "AAAA000101HDGXXX00", consentimientos = new List<object>() },
                },
            })),
        };

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var ruta = request.RequestUri!.AbsolutePath;
            if (request.Method != HttpMethod.Get || !await TokenValidoAsync(request))
            {
                return Json(HttpStatusCode.Unauthorized, """{"errors":["Token inválido."]}""");
            }

            if (ruta.StartsWith(RutaPacientes, StringComparison.Ordinal) && ruta.EndsWith(RutaIdentidad, StringComparison.Ordinal)
                && request.RequestUri.Query.StartsWith("?folioReferencia=QX-", StringComparison.Ordinal))
            {
                return Identidad(ruta[RutaPacientes.Length..^RutaIdentidad.Length]);
            }

            if (!ruta.StartsWith(Ruta, StringComparison.Ordinal))
            {
                return Json(HttpStatusCode.Unauthorized, """{"errors":["Ruta inválida."]}""");
            }

            var persona = ruta[Ruta.Length..];
            ConsultasPersonal.AddOrUpdate(persona, 1, (_, veces) => veces + 1);
            return persona switch
            {
                PersonalNoExiste => Json(HttpStatusCode.NotFound, """{"errors":["La persona no existe."]}"""),
                PersonalTrabajoSocialCaido => Json(HttpStatusCode.ServiceUnavailable, """{"errors":["No disponible."]}"""),
                PersonalTrabajoSocialSinConexion => throw new HttpRequestException("Trabajo Social no responde."),
                PersonalRespuestaInvalida => Json(HttpStatusCode.OK, """{"data":{"type":"personal","attributes":{}}}"""),
                _ => Json(HttpStatusCode.OK, JsonSerializer.Serialize(new
                {
                    data = new
                    {
                        type = "personal",
                        attributes = new
                        {
                            personalUuid = persona,
                            nombreCompleto = NombrePersona(persona),
                            puesto = "MEDICO_ESPECIALISTA",
                            especialidad = (string?)null,
                            cedulaProfesional = "12345678",
                            turno = "MATUTINO",
                            activo = persona != PersonalInactivo,
                        },
                    },
                })),
            };
        }
    }

    /// <summary>ENV-012: POST api/consumos, en { data: { type, attributes } }.</summary>
    /// <summary>
    /// ENV-010: guarda lo recibido; 400 si no cumple el contrato, o 201 con el folio
    /// FAR-DSP-{folioReferencia}, como el simulador.
    /// </summary>
    private sealed class FarmaciaFalsa : HttpMessageHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            if (request.Method != HttpMethod.Post || request.RequestUri!.AbsolutePath != "/api/despachos-hospitalarios"
                || !await TokenValidoAsync(request))
            {
                return Json(HttpStatusCode.Unauthorized, """{"errors":[]}""");
            }

            var datos = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(cancellationToken)).RootElement.GetProperty("data");
            var atributos = datos.GetProperty("attributes").Clone();
            DespachosFarmacia[atributos.GetProperty("pacienteUuid").GetString()!] = atributos;
            var partidas = atributos.GetProperty("partidas").EnumerateArray().ToList();
            var valido = datos.GetProperty("type").GetString() == "despachoHospitalario"
                && atributos.GetProperty("moduloOrigen").GetString() == "QX"
                && atributos.GetProperty("tipoDespacho").GetString() == "KIT_QUIRURGICO"
                && atributos.GetProperty("prioridad").GetString() == "NORMAL"
                && Texto(atributos, "folioReferencia") && Texto(atributos, "personalUuid") && Texto(atributos, "camaOSala")
                && partidas.TrueForAll(p => p.GetProperty("frecuenciaHoras").ValueKind == JsonValueKind.Null
                    && p.GetProperty("cantidadSolicitada").GetInt32() > 0 && Texto(p, "dosis") && Texto(p, "viaAdministracion"));
            var folio = "FAR-DSP-" + atributos.GetProperty("folioReferencia").GetString();
            var aceptado = JsonSerializer.Serialize(new
            {
                data = new
                {
                    type = "despachoHospitalario",
                    attributes = new { folioDespacho = folio, estado = "PREPARANDO", observacionesClinicas = Array.Empty<string>() },
                },
            });
            return (valido, partidas[0].GetProperty("claveMedicamento").GetString()) switch
            {
                (false, _) => Json(HttpStatusCode.BadRequest, """{"errors":[]}"""),
                (_, MedicamentoFarmaciaCaida) => Json(HttpStatusCode.ServiceUnavailable, """{"errors":[]}"""),
                (_, MedicamentoSinFolio) => Json(HttpStatusCode.Created, """{"data":{"type":"despachoHospitalario","attributes":{"estado":"PREPARANDO"}}}"""),
                (_, MedicamentoRespuestaIlegible) => Json(HttpStatusCode.Created, "no es json"),
                (_, MedicamentoRepetido) => Json(HttpStatusCode.OK, aceptado),
                _ => Json(HttpStatusCode.Created, aceptado),
            };
        }
    }

    private sealed class AlmacenFalso : HttpMessageHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var ruta = request.RequestUri!.AbsolutePath;
            if (request.Method == HttpMethod.Get && ruta.StartsWith(RutaArticulos, StringComparison.Ordinal) && await TokenValidoAsync(request))
            {
                return Articulo(Uri.UnescapeDataString(ruta[RutaArticulos.Length..]));
            }

            if (request.Method == HttpMethod.Post && ruta == RutaRequisiciones && await TokenValidoAsync(request))
            {
                return await RequisicionAsync(request, cancellationToken);
            }

            if (request.Method != HttpMethod.Post || ruta != "/api/consumos" || !await TokenValidoAsync(request))
            {
                return Json(HttpStatusCode.Unauthorized, """{"errors":[]}""");
            }

            var datos = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(cancellationToken)).RootElement.GetProperty("data");
            var atributos = datos.GetProperty("attributes").Clone();
            var clave = atributos.GetProperty("claveOrigen").GetString()!;
            ConsumosAlmacen[clave] = atributos;
            var articulos = atributos.GetProperty("articulos");
            var articulo = articulos[0];
            var valido = datos.GetProperty("type").GetString() == "consumoAlmacen"
                && articulos.GetArrayLength() == 1
                && atributos.GetProperty("moduloOrigen").GetString() == "QX"
                && Texto(atributos, "folioReferencia")
                && articulo.GetProperty("cantidad").GetInt32() > 0;
            return (articulo.GetProperty("claveArticulo").GetString(), valido) switch
            {
                (ArticuloNoExiste, _) => Json(HttpStatusCode.NotFound, """{"errors":["Un artículo no existe."]}"""),
                (ArticuloAlmacenCaido, _) => Json(HttpStatusCode.ServiceUnavailable, """{"errors":[]}"""),
                (_, false) => Json(HttpStatusCode.BadRequest, """{"errors":[]}"""),
                _ => Json(HttpStatusCode.Created, JsonSerializer.Serialize(new
                {
                    data = new { type = "consumoAlmacen", attributes = new { folioConsumo = "ALM-CON-" + clave } },
                })),
            };
        }
    }

    private const string RutaRequisiciones = "/api/requisiciones";

    /// <summary>
    /// ENV-011: guarda lo recibido; 404 si un artículo no existe, 503 si está caído, 400 si no
    /// cumple el contrato, o 201 con el folio ALM-REQ-{claveOrigen}, como el simulador.
    /// </summary>
    private static async Task<HttpResponseMessage> RequisicionAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var datos = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(cancellationToken)).RootElement.GetProperty("data");
        var atributos = datos.GetProperty("attributes").Clone();
        RequisicionesAlmacen[atributos.GetProperty("solicitanteUuid").GetString()!] = atributos;
        var claves = atributos.GetProperty("articulos").EnumerateArray().Select(a => a.GetProperty("claveArticulo").GetString()).ToList();
        var valida = datos.GetProperty("type").GetString() == "requisicion"
            && atributos.GetProperty("moduloOrigen").GetString() == "QX"
            && atributos.GetProperty("folioReferencia").ValueKind == JsonValueKind.Null
            && atributos.GetProperty("articulos").EnumerateArray().All(a => a.GetProperty("cantidad").GetInt32() > 0 && Texto(a, "unidad"));
        return (claves.Contains(ArticuloNoExiste), claves.Contains(ArticuloAlmacenCaido), valida) switch
        {
            (true, _, _) => Json(HttpStatusCode.NotFound, """{"errors":["Un artículo no existe."]}"""),
            (_, true, _) => Json(HttpStatusCode.ServiceUnavailable, """{"errors":[]}"""),
            (_, _, false) => Json(HttpStatusCode.BadRequest, """{"errors":[]}"""),
            _ => Json(HttpStatusCode.Created, JsonSerializer.Serialize(new
            {
                data = new
                {
                    type = "requisicion",
                    attributes = new { folioRequisicion = "ALM-REQ-" + atributos.GetProperty("claveOrigen").GetString(), estado = "RECIBIDA" },
                },
            })),
        };
    }

    /// <summary>ENV-013: los sets son instrumental; las claves ALM-EQ-, equipo; las demás, insumos.</summary>
    private const string RutaArticulos = "/api/articulos/";

    private static HttpResponseMessage Articulo(string clave) => clave switch
    {
        ArticuloNoExiste => Json(HttpStatusCode.NotFound, """{"errors":["El artículo no existe."]}"""),
        ArticuloAlmacenCaido => Json(HttpStatusCode.ServiceUnavailable, """{"errors":[]}"""),
        ArticuloSinTipo => Json(HttpStatusCode.OK, """{"data":{"type":"articulo","attributes":{"claveArticulo":"ALM-T-SIN-TIPO"}}}"""),
        _ => Json(HttpStatusCode.OK, JsonSerializer.Serialize(new
        {
            data = new
            {
                type = "articulo",
                attributes = new
                {
                    claveArticulo = clave,
                    nombre = "Artículo de prueba",
                    tipo = clave.StartsWith("ALM-SET-", StringComparison.Ordinal) ? "INSTRUMENTAL"
                        : clave.StartsWith("ALM-EQ-", StringComparison.Ordinal) ? "EQUIPO" : "INSUMO",
                    existencia = 3,
                    activo = true,
                },
            },
        })),
    };

    /// <summary>ENV-016: POST api/solicitudes, y ENV-017: GET api/solicitudes/{folio}, en { data: { type, attributes } }.</summary>
    private sealed class ImagenologiaFalso : HttpMessageHandler
    {
        private const string RutaSolicitudes = "/api/solicitudes";
        private const string PrefijoFolio = "IMG-";
        private static readonly List<string> Estudios = ["FLUOROSCOPIA", "RADIOGRAFIA_PORTATIL"];

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var ruta = request.RequestUri!.AbsolutePath;
            if (!await TokenValidoAsync(request))
            {
                return Json(HttpStatusCode.Unauthorized, """{"errors":[]}""");
            }

            return request.Method == HttpMethod.Post && ruta == RutaSolicitudes
                ? Solicitud(JsonDocument.Parse(await request.Content!.ReadAsStringAsync(cancellationToken)).RootElement.GetProperty("data"))
                : Consulta(Uri.UnescapeDataString(ruta[(RutaSolicitudes.Length + 1)..]));
        }

        /// <summary>Repetidos por claveOrigen: responde 200 con el mismo folio.</summary>
        private static HttpResponseMessage Solicitud(JsonElement datos)
        {
            var atributos = datos.GetProperty("attributes").Clone();
            var clave = atributos.GetProperty("claveOrigen").GetString()!;
            var nueva = SolicitudesImagen.TryAdd(clave, atributos);
            var cuerpo = Cuerpo(new { folioSolicitud = PrefijoFolio + clave, estado = "SOLICITADA" });
            return (atributos.GetProperty("pacienteUuid").GetString(), SolicitudValida(datos, atributos), nueva) switch
            {
                (PacienteImagenologiaCaida, _, _) => Json(HttpStatusCode.ServiceUnavailable, """{"errors":[]}"""),
                (_, false, _) => Json(HttpStatusCode.BadRequest, """{"errors":[]}"""),
                (_, _, true) => Json(HttpStatusCode.Created, cuerpo),
                _ => Json(HttpStatusCode.OK, cuerpo),
            };
        }

        private static bool SolicitudValida(JsonElement datos, JsonElement atributos) =>
            datos.GetProperty("type").GetString() == "solicitudEstudio"
            && atributos.GetProperty("moduloOrigen").GetString() == "QX"
            && Estudios.Contains(atributos.GetProperty("estudio").GetString()!)
            && atributos.GetProperty("prioridad").GetString() == "URGENTE"
            && atributos.GetProperty("indicaciones").GetString()!.StartsWith("Sala ", StringComparison.Ordinal)
            && Texto(atributos, "folioReferencia") && Texto(atributos, "pacienteUuid") && Texto(atributos, "medicoSolicitanteUuid");

        /// <summary>Un folio que dio, o uno de los prefijos de prueba; cualquier otro, 404.</summary>
        private static HttpResponseMessage Consulta(string folio)
        {
            var recibida = folio.StartsWith(PrefijoFolio, StringComparison.Ordinal)
                && SolicitudesImagen.TryGetValue(folio[PrefijoFolio.Length..], out var atributos)
                ? atributos.GetProperty("estudio").GetString()
                : null;
            var estudio = folio switch
            {
                _ when folio.StartsWith(FolioImagenFluoroscopia, StringComparison.Ordinal) => "FLUOROSCOPIA",
                _ when folio.StartsWith(FolioImagenRadiografia, StringComparison.Ordinal) => "RADIOGRAFIA_PORTATIL",
                _ => recibida,
            };
            return (folio, estudio) switch
            {
                (FolioImagenCaida, _) => Json(HttpStatusCode.ServiceUnavailable, """{"errors":[]}"""),
                (_, null) => Json(HttpStatusCode.NotFound, """{"errors":[]}"""),
                _ => Json(HttpStatusCode.OK, Cuerpo(new { folioSolicitud = folio, estudio, estado = "PROGRAMADA", fechaActualizacion = FechaImagenologia })),
            };
        }

        private static string Cuerpo(object atributos) =>
            JsonSerializer.Serialize(new { data = new { type = "solicitudEstudio", attributes = atributos } });
    }

    /// <summary>
    /// ENV-001: GET api/pacientes/{pacienteUuid}/resumen-clinico, y ENV-002: POST
    /// api/documentos-clinicos, en { data: { type, attributes } }.
    /// </summary>
    private sealed class ExpedienteFalso : HttpMessageHandler
    {
        private const string RutaPacientes = "/api/pacientes/";
        private const string RutaResumen = "/resumen-clinico";
        private const string RutaDocumentos = "/api/documentos-clinicos";
        private static readonly List<string> TiposDocumento = ["NOTA_ANESTESICA", "NOTA_POSTOPERATORIA", "INCIDENCIA_QUIRURGICA"];

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var ruta = request.RequestUri!.AbsolutePath;
            if (request.Method == HttpMethod.Post && ruta == RutaDocumentos && await TokenValidoAsync(request))
            {
                return Documento(JsonDocument.Parse(await request.Content!.ReadAsStringAsync(cancellationToken)).RootElement.GetProperty("data"));
            }

            if (request.Method != HttpMethod.Get || !ruta.StartsWith(RutaPacientes, StringComparison.Ordinal)
                || !ruta.EndsWith(RutaResumen, StringComparison.Ordinal) || !await TokenValidoAsync(request))
            {
                return Json(HttpStatusCode.Unauthorized, """{"errors":[]}""");
            }

            var paciente = ruta[RutaPacientes.Length..^RutaResumen.Length];
            return paciente switch
            {
                PacienteSinExpediente => Json(HttpStatusCode.NotFound, """{"errors":[]}"""),
                PacienteExpedienteCaido => throw new HttpRequestException("Expediente no responde."),
                PacienteSinGrupo => Resumen(paciente, null, null),
                PacienteGrupoSinSangre => Resumen(paciente, "B", "NEGATIVO"),
                PacienteDisponibilidadCaida => Resumen(paciente, "AB", "NEGATIVO"),
                _ => Resumen(paciente, "O", "POSITIVO"),
            };
        }

        /// <summary>Repetidos por moduloOrigen + folioReferencia: responde 200 con el mismo folio (ENV-002).</summary>
        private static HttpResponseMessage Documento(JsonElement datos)
        {
            var atributos = datos.GetProperty("attributes").Clone();
            var folioReferencia = atributos.GetProperty("folioReferencia").GetString()!;
            var previos = Documentos.TryGetValue(folioReferencia, out var lista) ? lista.Count : 0;
            Documentos.AddOrUpdate(folioReferencia, [atributos], (_, anteriores) => [.. anteriores, atributos]);
            var cuerpo = JsonSerializer.Serialize(new
            {
                data = new { type = "documentoClinico", attributes = new { folioDocumento = "EXP-DOC-" + folioReferencia } },
            });
            return (atributos.GetProperty("pacienteUuid").GetString(), DocumentoValido(datos, atributos), previos) switch
            {
                (PacienteDocumentoCaido, _, _) => Json(HttpStatusCode.ServiceUnavailable, """{"errors":[]}"""),
                (_, false, _) => Json(HttpStatusCode.BadRequest, """{"errors":[]}"""),
                (_, _, 0) => Json(HttpStatusCode.Created, cuerpo),
                _ => Json(HttpStatusCode.OK, cuerpo),
            };
        }

        private static bool DocumentoValido(JsonElement datos, JsonElement atributos) =>
            datos.GetProperty("type").GetString() == "documentoClinico"
            && TiposDocumento.Contains(atributos.GetProperty("tipoDocumento").GetString()!)
            && atributos.GetProperty("moduloOrigen").GetString() == "QX"
            && atributos.GetProperty("folioReferencia").GetString()!.Length <= 30
            && Texto(atributos, "autorPersonalUuid")
            && !atributos.GetProperty("fechaHora").GetString()!.EndsWith('Z')
            && atributos.GetProperty("contenido").ValueKind == JsonValueKind.Object;

        /// <summary>Sin medicamentosActuales, que está por confirmar (ENV-001).</summary>
        private static HttpResponseMessage Resumen(string paciente, string? grupo, string? rh) => Json(HttpStatusCode.OK, JsonSerializer.Serialize(new
        {
            data = new
            {
                type = "resumenClinico",
                attributes = new
                {
                    pacienteUuid = paciente,
                    grupoSanguineo = grupo,
                    rh,
                    alergias = new List<object> { new { sustancia = "Penicilina", reaccion = "Urticaria", gravedad = "MODERADA" } },
                    diagnosticos = new List<object> { new { codigoCie10 = "K35.8", descripcion = "Apendicitis aguda", fecha = "2026-12-05" } },
                },
            },
        }));
    }

    /// <summary>ENV-014: POST api/reservas-cama, y ENV-015: POST api/ingresos-postoperatorios, en { data: { type, attributes } }.</summary>
    private sealed class PisoFalso : HttpMessageHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var ruta = request.RequestUri!.AbsolutePath;
            if (!await TokenValidoAsync(request) || ruta is not ("/api/reservas-cama" or "/api/ingresos-postoperatorios"))
            {
                return Json(HttpStatusCode.Unauthorized, """{"errors":[]}""");
            }

            if (ruta == "/api/ingresos-postoperatorios")
            {
                return Ingreso(JsonDocument.Parse(await request.Content!.ReadAsStringAsync(cancellationToken)).RootElement.GetProperty("data"));
            }

            var datos = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(cancellationToken)).RootElement.GetProperty("data");
            var atributos = datos.GetProperty("attributes").Clone();
            var paciente = atributos.GetProperty("pacienteUuid").GetString()!;
            PedidosCama[paciente] = atributos;
            return paciente switch
            {
                PacienteHospitalizado => Json(HttpStatusCode.Conflict, """{"errors":[]}"""),
                PacientePisoCaido => Json(HttpStatusCode.ServiceUnavailable, """{"errors":[]}"""),
                PacientePisoSinFolio => Json(HttpStatusCode.Created, """{"data":{"type":"reservaCama","attributes":{"folioReserva":null}}}"""),
                _ when !Valida(datos, atributos) => Json(HttpStatusCode.BadRequest, """{"errors":[]}"""),
                _ => Json(HttpStatusCode.Created, JsonSerializer.Serialize(new
                {
                    data = new
                    {
                        type = "reservaCama",
                        attributes = new
                        {
                            folioReserva = "PH-RC-" + atributos.GetProperty("folioReferencia").GetString(),
                            servicio = "RECUPERACION_QUIRURGICA",
                            estado = "SOLICITADA",
                            habitacion = (string?)null,
                            cama = (string?)null,
                        },
                    },
                })),
            };
        }

        /// <summary>ENV-015: la misma claveOrigen recibe el mismo folio de ingreso.</summary>
        private static HttpResponseMessage Ingreso(JsonElement datos)
        {
            var atributos = datos.GetProperty("attributes").Clone();
            var folioCirugia = atributos.GetProperty("folioReferencia").GetString()!;
            Ingresos.AddOrUpdate(folioCirugia, [atributos], (_, previos) => [.. previos, atributos]);
            var reserva = atributos.GetProperty("folioReserva");
            return (reserva.ValueKind == JsonValueKind.String ? reserva.GetString() : null, atributos.GetProperty("pacienteUuid").GetString()) switch
            {
                (ReservaNoExiste, _) => Json(HttpStatusCode.NotFound, """{"errors":[]}"""),
                (ReservaRechazada, _) => Json(HttpStatusCode.Conflict, """{"errors":[]}"""),
                (_, PacienteEntregaCaida) => Json(HttpStatusCode.ServiceUnavailable, """{"errors":[]}"""),
                _ when !IngresoValido(datos, atributos) => Json(HttpStatusCode.BadRequest, """{"errors":[]}"""),
                _ => Json(HttpStatusCode.Created, JsonSerializer.Serialize(new
                {
                    data = new
                    {
                        type = "ingresoPostoperatorio",
                        attributes = new { folioIngreso = "PH-ING-" + atributos.GetProperty("claveOrigen").GetString()![^8..], estado = "RECIBIDO" },
                    },
                })),
            };
        }

        private static bool IngresoValido(JsonElement datos, JsonElement atributos) =>
            datos.GetProperty("type").GetString() == "ingresoPostoperatorio"
            && atributos.GetProperty("moduloOrigen").GetString() == "QX"
            && Texto(atributos, "claveOrigen")
            && Texto(atributos, "procedimientoRealizado")
            && Texto(atributos, "tipoAnestesia")
            && Texto(atributos, "indicacionesPostoperatorias")
            && Texto(atributos, "entregadoPorUuid")
            && !atributos.GetProperty("horaSalidaSala").GetString()!.EndsWith('Z');

        private static bool Valida(JsonElement datos, JsonElement atributos) =>
            datos.GetProperty("type").GetString() == "reservaCama"
            && atributos.GetProperty("moduloOrigen").GetString() == "QX"
            && atributos.GetProperty("servicio").GetString() == "RECUPERACION_QUIRURGICA"
            && Texto(atributos, "claveOrigen")
            && Texto(atributos, "folioReferencia")
            && !atributos.GetProperty("fechaIngresoEstimada").GetString()!.EndsWith('Z');
    }
}
