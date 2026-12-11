using System.Net;
using System.Net.Http.Headers;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Domain.POCOS;
using Quirofano.Api.Presenters.Interfaces;
using Quirofano.Api.Test.BaseDatos;
using Quirofano.Api.Test.config;
using Quirofano.Api.Test.Helpers;

namespace Quirofano.Api.Test.controllers;

/// <summary>
/// Acuerdo provisional de la llave común: la API externa acepta los tokens de Consulta Externa, y
/// Quirófano firma con ella para los módulos que la aceptan.
/// </summary>
public class LlaveComunControllerTest(QuirofanoApiLlaveComunFactory factory) : IClassFixture<QuirofanoApiLlaveComunFactory>
{
    private const string Procedimientos = "/api/externa/v1/procedimientos";
    private const string Solicitud = "/api/externa/v1/solicitudes-cirugia";
    private const string Programa = "/api/externa/v1/cirugias?fecha=2026-12-10";
    private const string Bitacora = "/api/externa/v1/bitacora-accesos?desde=2026-12-10T00:00:00&hasta=2026-12-10T23:59:59";

    /// <summary>Un token válido de Consulta Externa entra a sus endpoints, aunque su sub sea largo.</summary>
    [Theory]
    [InlineData(Procedimientos, "consulta-externa", HttpStatusCode.OK)]
    [InlineData(Solicitud + "/QX-SOL-NO-EXISTE", "consulta-externa", HttpStatusCode.NotFound)]
    [InlineData(Procedimientos, "un-sujeto-de-otro-modulo-mucho-mas-largo-que-la-columna-de-usuario-de-la-bitacora", HttpStatusCode.OK)]
    public async Task TokenDeConsultaExterna_EnLaApiExterna_SeAcepta(string ruta, string sujeto, HttpStatusCode esperado)
    {
        using var cliente = Cliente(factory, new TokenComun { Sujeto = sujeto });

        using var respuesta = await cliente.GetAsync(ruta);

        Assert.Equal(esperado, respuesta.StatusCode);
    }

    /// <summary>
    /// 403 para un módulo que no está en ModulosLlaveComun, un token con varios módulos aunque uno
    /// sea CE, un rol que no es SERVICIO o un endpoint que no es de Consulta Externa. Nada se guarda.
    /// </summary>
    [Theory]
    [InlineData("URG", Roles.Servicio, "GET", Procedimientos)]
    [InlineData("URG", Roles.Servicio, "POST", Solicitud)]
    [InlineData("PH", Roles.Servicio, "GET", Procedimientos)]
    [InlineData("LAB", Roles.Servicio, "GET", "/api/externa/v1/bitacora-accesos")]
    [InlineData("", Roles.Servicio, "GET", Procedimientos)]
    [InlineData("CE", Roles.Jefe, "GET", Procedimientos)]
    [InlineData("CE", Roles.Servicio, "GET", "/api/externa/v1/bitacora-accesos")]
    [InlineData("CE,TS", Roles.Servicio, "GET", Programa)]
    [InlineData("CE,SEG", Roles.Servicio, "GET", Bitacora)]
    [InlineData("CE", "QX_JEFE,QX_CIRUJANO", "GET", Procedimientos)]
    [InlineData("URG,CE", Roles.Servicio, "GET", Procedimientos)]
    [InlineData("CE,CE", Roles.Servicio, "GET", Procedimientos)]
    public async Task TokenComun_SinPermiso_403(string modulo, string rol, string metodo, string ruta)
    {
        using var cliente = Cliente(factory, new TokenComun { Modulo = modulo, Rol = rol });
        var antes = await FotoBaseDatos.TomarAsync(factory.Conexion);
        using var peticion = new HttpRequestMessage(new HttpMethod(metodo), ruta);

        using var respuesta = await cliente.SendAsync(peticion);

        Assert.Equal(HttpStatusCode.Forbidden, respuesta.StatusCode);
        Assert.Contains(CodigosError.SinPermiso, await respuesta.Content.ReadAsStringAsync());
        Assert.Equal(antes, await FotoBaseDatos.TomarAsync(factory.Conexion));
    }

    /// <summary>
    /// Un segundo claim de módulo, se escriba como se escriba, deja al token sin rol: ni lee la
    /// bitácora de accesos ni el programa del día, y queda registrado sin rol.
    /// </summary>
    [Theory]
    [InlineData("ce-con-Modulo-seg", "Modulo", "SEG", Bitacora)]
    [InlineData("ce-con-MODULO-seg", "MODULO", "SEG", Bitacora)]
    [InlineData("ce-con-Modulo-ts", "Modulo", "TS", Programa)]
    [InlineData("ce-con-MODULO-ts", "MODULO", "TS", Programa)]
    [InlineData("ce-repetido", "mOdUlO", "CE", Procedimientos)]
    public async Task TokenComun_ConOtroClaimDeModulo_403(string sujeto, string nombre, string valor, string ruta)
    {
        using var cliente = Cliente(factory, new TokenComun { Sujeto = sujeto, OtroNombre = nombre, OtroValor = valor });

        using var respuesta = await cliente.GetAsync(ruta);

        Assert.Equal(HttpStatusCode.Forbidden, respuesta.StatusCode);
        Assert.Contains(CodigosError.SinPermiso, await respuesta.Content.ReadAsStringAsync());
        Assert.Equal(["null"], await AccesosRegistrados.RolesDeAsync(factory, sujeto));
    }

    /// <summary>
    /// Del token solo pasan el sub, el rol SERVICIO y el módulo validado: los roles de más no llegan
    /// a la bitácora, y un único módulo vale aunque su nombre venga con mayúsculas.
    /// </summary>
    [Theory]
    [InlineData("ce-con-roles-extra", "modulo", "QX_JEFE,SERVICIO", null, null)]
    [InlineData("ce-con-Rol-extra", "modulo", Roles.Servicio, "Rol", Roles.Jefe)]
    [InlineData("ce-con-ROL-extra", "modulo", Roles.Servicio, "ROL", Roles.Jefe)]
    [InlineData("ce-escrito-MODULO", "MODULO", Roles.Servicio, null, null)]
    public async Task TokenComun_ConClaimsDeMas_SoloEntraComoServicio(
        string sujeto, string nombreModulo, string roles, string? otroNombre, string? otroValor)
    {
        using var cliente = Cliente(factory, new TokenComun
        {
            Sujeto = sujeto,
            NombreModulo = nombreModulo,
            Rol = roles,
            OtroNombre = otroNombre,
            OtroValor = otroValor,
        });

        using var respuesta = await cliente.GetAsync(Procedimientos);

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.Equal([Roles.Servicio], await AccesosRegistrados.RolesDeAsync(factory, sujeto));
    }

    /// <summary>Con la clave modulo repetida en el contenido del token, tampoco se llega a lo de otro módulo.</summary>
    [Theory]
    [InlineData("CE", "SEG", Bitacora)]
    [InlineData("SEG", "CE", Bitacora)]
    [InlineData("CE", "TS", Programa)]
    [InlineData("TS", "CE", Programa)]
    public async Task TokenComun_ConLaClaveRepetida_NoEntra(string primero, string segundo, string ruta)
    {
        var desde = Reloj.Inicio.ToUnixTimeSeconds();
        using var cliente = factory.CreateClient();
        cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(TiposRespuesta.Bearer, TokenComun.FirmarContenido(
            $$"""
            {"iss":"hospital-seguridad","aud":"hospital-api","sub":"ce-clave-repetida","rol":"SERVICIO",
             "modulo":"{{primero}}","modulo":"{{segundo}}","nbf":{{desde}},"exp":{{desde + 3600}}}
            """));

        using var respuesta = await cliente.GetAsync(ruta);

        Assert.Contains(respuesta.StatusCode, new[] { HttpStatusCode.Unauthorized, HttpStatusCode.Forbidden });
    }

    /// <summary>401 con otra firma, otro emisor, otra audiencia o un token vencido.</summary>
    [Theory]
    [InlineData("otra-llave-que-no-es-la-comun-0123456789abcdef", "hospital-seguridad", "hospital-api", 0)]
    [InlineData(QuirofanoApiFactory.LlavePrueba, "hospital-seguridad", "hospital-api", 0)]
    [InlineData(QuirofanoApiLlaveComunFactory.LlaveComun, "otro-emisor", "hospital-api", 0)]
    [InlineData(QuirofanoApiLlaveComunFactory.LlaveComun, "hospital-quirofano", "quirofano-api", 0)]
    [InlineData(QuirofanoApiLlaveComunFactory.LlaveComun, "hospital-seguridad", "otra-audiencia", 0)]
    [InlineData(QuirofanoApiLlaveComunFactory.LlaveComun, "hospital-seguridad", "hospital-api", 61)]
    public async Task TokenComun_FirmaEmisorOVigenciaIncorrectos_401(string llave, string emisor, string audiencia, int emitidoHaceMinutos)
    {
        using var cliente = Cliente(factory,
            new TokenComun { Llave = llave, Emisor = emisor, Audiencia = audiencia, EmitidoHaceMinutos = emitidoHaceMinutos });

        using var respuesta = await cliente.GetAsync(Procedimientos);

        await ErroresEsperados.AfirmarAsync(respuesta, HttpStatusCode.Unauthorized, CodigosError.TokenRequerido);
    }

    /// <summary>401, nunca 500, para algo con forma de token que no se puede leer.</summary>
    [Theory]
    [InlineData("a.b.c")]
    [InlineData("eyJhbGciOiJIUzI1NiJ9.no-es-json.firma")]
    [InlineData("eyJhbGciOiJIUzI1NiJ9.bm8gZXMganNvbg.firma")]
    [InlineData("eyJhbGciOiJIUzI1NiJ9.W10.firma")]
    [InlineData("..")]
    public async Task TokenMalFormado_EnLaApiExterna_401(string token)
    {
        using var cliente = factory.CreateClient();
        cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(TiposRespuesta.Bearer, token);

        using var respuesta = await cliente.GetAsync(Procedimientos);

        await ErroresEsperados.AfirmarAsync(respuesta, HttpStatusCode.Unauthorized, CodigosError.TokenRequerido);
    }

    /// <summary>La API interna nunca acepta la llave común, sea cual sea el rol que diga el token.</summary>
    [Theory]
    [InlineData(Roles.Servicio, "GET", "/api/interna/salas")]
    [InlineData(Roles.Jefe, "GET", "/api/interna/salas")]
    [InlineData(Roles.Jefe, "POST", "/api/interna/salas")]
    [InlineData(Roles.Cirujano, "GET", "/api/interna/programa")]
    public async Task TokenComun_EnLaApiInterna_401(string rol, string metodo, string ruta)
    {
        using var cliente = Cliente(factory, new TokenComun { Rol = rol });
        var antes = await FotoBaseDatos.TomarAsync(factory.Conexion);
        using var peticion = new HttpRequestMessage(new HttpMethod(metodo), ruta);

        using var respuesta = await cliente.SendAsync(peticion);

        await ErroresEsperados.AfirmarAsync(respuesta, HttpStatusCode.Unauthorized, CodigosError.TokenRequerido);
        Assert.Equal(antes, await FotoBaseDatos.TomarAsync(factory.Conexion));
    }

    /// <summary>Con la llave vacía el esquema está apagado, y una llave demasiado corta no deja arrancar la API.</summary>
    [Theory]
    [InlineData("")]
    [InlineData("corta")]
    public async Task LlaveComun_VaciaOCorta_NoSeAcepta(string llave)
    {
        using var otra = factory.WithWebHostBuilder(builder => builder.UseSetting(OpcionesLlaveComun.VariableLlave, llave));
        if (llave.Length > 0)
        {
            Assert.Throws<OptionsValidationException>(() => otra.CreateClient());
            return;
        }

        using var cliente = Cliente(otra, new TokenComun());

        using var respuesta = await cliente.GetAsync(Procedimientos);

        await ErroresEsperados.AfirmarAsync(respuesta, HttpStatusCode.Unauthorized, CodigosError.TokenRequerido);
    }

    /// <summary>
    /// A los módulos de ModulosDestinoLlaveComun (por defecto Farmacia, o los que diga la variable) les
    /// llega el token firmado con la llave común; a los demás, el de siempre con emisor
    /// hospital-quirofano. Con la llave vacía, todos reciben el de siempre.
    /// </summary>
    [Theory]
    [InlineData(ModulosFalsos.LlaveComun, "", true, false)]
    [InlineData("", "", false, false)]
    [InlineData(ModulosFalsos.LlaveComun, "Almacen", false, true)]
    [InlineData(ModulosFalsos.LlaveComun, " farmacia , Almacen ", true, true)]
    [InlineData("", "Farmacia,Almacen", false, false)]
    public async Task TokenDeServicio_SegunElModuloDestino_SeFirmaConSuLlave(
        string llave, string destinos, bool farmaciaConLlaveComun, bool almacenConLlaveComun)
    {
        var enviados = new TokensEnviados();
        using var api = factory.WithWebHostBuilder(builder =>
        {
            builder.UseSetting(OpcionesLlaveComun.VariableLlave, llave);
            builder.UseSetting(OpcionesLlaveComun.VariableModulosDestino, destinos);
            builder.ConfigureTestServices(enviados.Registrar);
        });
        using var anestesiologo = await ApiCliente.CrearConTokenAsync(api, CuentasPrueba.Medicamentos);
        using var jefe = await ApiCliente.CrearConTokenAsync(api, CuentasPrueba.RequisicionJefe);

        // La cirugía de las fallas de Farmacia: MedicamentosControllerTest no revisa lo que Farmacia recibe de ella.
        using var pedido = await anestesiologo.PostAsync(Rutas.Medicamentos(MedicamentosPrueba.FarmaciaNoRecibe),
            MedicamentosControllerTest.Cuerpo(MedicamentosPrueba.AnestesiologoUuid, "010.000.0242.00|200 mg|INTRAVENOSA|1"));
        using var requisicion = await jefe.PostAsync(Rutas.Requisiciones,
            RequisicionesControllerTest.Cuerpo(Guid.CreateVersion7().ToString(), "ALM-GASA-10X10:1:PIEZA"));

        Assert.Equal(HttpStatusCode.Created, pedido.StatusCode);
        Assert.Equal(HttpStatusCode.Created, requisicion.StatusCode);
        await AfirmarFirmaAsync(enviados.De(nameof(IFarmaciaCliente)), farmaciaConLlaveComun);
        await AfirmarFirmaAsync(enviados.De(nameof(IAlmacenCliente)), almacenConLlaveComun);
    }

    /// <summary>QX_MODULOS_LLAVE_COMUN cambia a qué módulos se les acepta la llave común; vacía, solo CE.</summary>
    [Theory]
    [InlineData("", "CE", HttpStatusCode.OK)]
    [InlineData("", "URG", HttpStatusCode.Forbidden)]
    [InlineData("URG", "URG", HttpStatusCode.OK)]
    [InlineData("URG", "CE", HttpStatusCode.Forbidden)]
    [InlineData(" CE , URG ", "CE", HttpStatusCode.OK)]
    [InlineData(" CE , URG ", "URG", HttpStatusCode.OK)]
    public async Task ModulosDeLaVariable_DecidenQuienEntra(string modulos, string modulo, HttpStatusCode esperado)
    {
        using var api = factory.WithWebHostBuilder(builder => builder.UseSetting(OpcionesLlaveComun.VariableModulos, modulos));
        using var cliente = Cliente(api, new TokenComun { Modulo = modulo });

        using var respuesta = await cliente.GetAsync(Procedimientos);

        Assert.Equal(esperado, respuesta.StatusCode);
    }

    private static async Task AfirmarFirmaAsync(string token, bool conLlaveComun)
    {
        var (emisor, llave) = conLlaveComun
            ? ("hospital-seguridad", ModulosFalsos.LlaveComun)
            : ("hospital-quirofano", ModulosFalsos.LlaveServicio);
        Assert.True(await ModulosFalsos.TokenDeQuirofanoAsync(token, emisor, llave));
        var leido = new JsonWebToken(token);
        Assert.Equal("HS256", leido.Alg);
        Assert.Equal(emisor, leido.Issuer);
        Assert.Equal(["hospital-api"], leido.Audiences);
        Assert.Equal("quirofano", leido.Subject);
        Assert.Equal("QX", leido.GetClaim(Claims.Modulo).Value);
        Assert.Equal(Roles.Servicio, leido.GetClaim(Claims.Rol).Value);
        Assert.Equal(TimeSpan.FromHours(1), leido.ValidTo - leido.IssuedAt);
    }

    private static HttpClient Cliente(WebApplicationFactory<Program> api, TokenComun token)
    {
        var cliente = api.CreateClient();
        cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(TiposRespuesta.Bearer, token.Firmar());
        return cliente;
    }
}
