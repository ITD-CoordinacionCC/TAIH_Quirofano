using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Quirofano.Api.Infraestructura.Clientes;
using Quirofano.Api.Domain.POCOS;
using Quirofano.Api.Infraestructura.Context;
using Quirofano.Api.Infraestructura.Repository;
using Quirofano.Api.Infraestructura.services;
using Quirofano.Api.Presenters.Interfaces;

namespace Quirofano.Api.Infraestructura;

public static class DependencyContainer
{
    public static IServiceCollection AddInfraestructuraServices(
        this IServiceCollection services, IConfiguration configuracion)
    {
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<IConexiones, Conexiones>();
        services.AddScoped<ICuentasRepository, CuentasRepository>();
        services.AddScoped<ISalasRepository, SalasRepository>();
        services.AddScoped<ISolicitudesRepository, SolicitudesRepository>();
        services.AddScoped<ICirugiasRepository, CirugiasRepository>();
        services.AddScoped<IProcedimientosRepository, ProcedimientosRepository>();
        services.AddScoped<ICirugiaSeguraRepository, CirugiaSeguraRepository>();
        services.AddScoped<IEquipoQuirurgicoRepository, EquipoQuirurgicoRepository>();
        services.AddScoped<IVerificacionRepository, VerificacionRepository>();
        services.AddScoped<IEntregaRepository, EntregaRepository>();
        services.AddScoped<IAnestesiaRepository, AnestesiaRepository>();
        services.AddScoped<INotaPostoperatoriaRepository, NotaPostoperatoriaRepository>();
        services.AddScoped<IProgramacionCirugiaRepository, ProgramacionCirugiaRepository>();
        services.AddScoped<ISangreTransoperatoriaRepository, SangreTransoperatoriaRepository>();
        services.AddScoped<IEstudiosImagenRepository, EstudiosImagenRepository>();
        services.AddScoped<IConsumosRepository, ConsumosRepository>();
        services.AddScoped<IProgramaRepository, ProgramaRepository>();
        services.AddScoped<IFichaCirugiaRepository, FichaCirugiaRepository>();
        services.AddScoped<IBitacoraRepository, BitacoraRepository>();
        services.AddScoped<IRequisicionesRepository, RequisicionesRepository>();
        services.AddScoped<IAccesosRepository, AccesosRepository>();
        services.AddScoped<IDespachosRepository, DespachosRepository>();
        services.AddScoped<IIncidenciasRepository, IncidenciasRepository>();
        services.AddScoped<IAntecedentesPreoperatorios, AntecedentesPreoperatoriosService>();
        services.AddClientesModulos(configuracion);
        services.AddSingleton<IHoraLocal, HoraLocal>();
        services.AddOptions<OpcionesHospital>()
            .Bind(configuracion.GetSection(OpcionesHospital.Seccion))
            .Validate(o => TimeZoneInfo.TryFindSystemTimeZoneById(o.ZonaHoraria, out _),
                "Hospital:ZonaHoraria debe ser una zona horaria válida, como America/Mexico_City.")
            .ValidateOnStart();
        services.AddSingleton<IGeneradorToken, GeneradorToken>();
        services.AddOptions<OpcionesSeguridad>()
            .Bind(configuracion.GetSection(OpcionesSeguridad.Seccion))
            .Validate(o => Uri.TryCreate(o.Url, UriKind.Absolute, out _), "Seguridad:Url (QX_SEGURIDAD_URL) debe ser una URL absoluta.")
            .Validate(o => o.ClientId.Length > 0 && o.ClientSecret.Length > 0,
                "Faltan Seguridad:ClientId (QX_SEGURIDAD_CLIENT_ID) o Seguridad:ClientSecret (QX_SEGURIDAD_CLIENT_SECRET).")
            .ValidateOnStart();
        services.AddOptions<OpcionesJwt>()
            .Bind(configuracion.GetSection(OpcionesJwt.Seccion))
            .Validate(o => o.Llave.Length >= OpcionesJwt.LlaveLongitudMinima,
                $"Jwt:Llave debe tener al menos {OpcionesJwt.LlaveLongitudMinima} caracteres.")
            .ValidateOnStart();
        return services;
    }

    /// <summary>Un HttpClient tipado por módulo consumido, con su URL, su tiempo de espera y el token de servicio.</summary>
    private static void AddClientesModulos(this IServiceCollection services, IConfiguration configuracion)
    {
        services.AddOptions<OpcionesLlaveComun>()
            .Bind(configuracion.GetSection(OpcionesLlaveComun.Seccion))
            .Configure<IConfiguration>((opciones, valores) =>
            {
                opciones.Llave = valores[OpcionesLlaveComun.VariableLlave] ?? string.Empty;
                opciones.Modulos = Lista(valores, OpcionesLlaveComun.VariableModulos, OpcionesLlaveComun.SeccionModulos);
            })
            .Validate(o => !o.Activa || o.Llave.Length >= OpcionesJwt.LlaveLongitudMinima,
                $"{OpcionesLlaveComun.VariableLlave} debe estar vacía o tener al menos {OpcionesJwt.LlaveLongitudMinima} caracteres.")
            .ValidateOnStart();
        services.AddHttpClient(TokensDeServicio.ClienteHttp, (proveedor, cliente) =>
        {
            var seguridad = proveedor.GetRequiredService<IOptions<OpcionesSeguridad>>().Value;
            cliente.BaseAddress = new Uri(seguridad.Url.EndsWith('/') ? seguridad.Url : seguridad.Url + "/");
            cliente.Timeout = TimeSpan.FromSeconds(seguridad.TimeoutSegundos);
        });
        services.AddSingleton<TokensDeServicio>();
        services.AddClienteModulo<IBancoSangreCliente, BancoSangreCliente>(configuracion, OpcionesModulo.BancoSangre);
        services.AddClienteModulo<IPisoCliente, PisoCliente>(configuracion, OpcionesModulo.Piso);
        services.AddClienteModulo<ITrabajoSocialCliente, TrabajoSocialCliente>(configuracion, OpcionesModulo.TrabajoSocial);
        services.AddClienteModulo<IExpedienteCliente, ExpedienteCliente>(configuracion, OpcionesModulo.Expediente);
        services.AddClienteModulo<IImagenologiaCliente, ImagenologiaCliente>(configuracion, OpcionesModulo.Imagenologia);
        services.AddClienteModulo<IAlmacenCliente, AlmacenCliente>(configuracion, OpcionesModulo.Almacen);
        services.AddClienteModulo<IFarmaciaCliente, FarmaciaCliente>(configuracion, OpcionesModulo.Farmacia);
    }

    private static void AddClienteModulo<TInterfaz, TCliente>(
        this IServiceCollection services, IConfiguration configuracion, string modulo)
        where TInterfaz : class
        where TCliente : class, TInterfaz
    {
        services.AddOptions<OpcionesModulo>(modulo)
            .Bind(configuracion.GetSection($"{OpcionesModulo.Seccion}:{modulo}"))
            .Validate(o => Uri.TryCreate(o.Url, UriKind.Absolute, out _) && o.TimeoutSegundos > 0,
                $"{OpcionesModulo.Seccion}:{modulo} necesita una Url absoluta y TimeoutSegundos mayor que cero.")
            .ValidateOnStart();
        services.AddHttpClient<TInterfaz, TCliente>((proveedor, cliente) =>
            {
                var opciones = proveedor.GetRequiredService<IOptionsMonitor<OpcionesModulo>>().Get(modulo);
                cliente.BaseAddress = new Uri(opciones.Url.EndsWith('/') ? opciones.Url : opciones.Url + "/");
                cliente.Timeout = TimeSpan.FromSeconds(opciones.TimeoutSegundos);
            })
            .AddHttpMessageHandler(proveedor =>
                new TokenServicioHandler(proveedor.GetRequiredService<TokensDeServicio>()));
    }

    /// <summary>La lista de la variable de entorno, separada por comas; si está vacía, la de appsettings.</summary>
    private static List<string> Lista(IConfiguration valores, string variable, string seccion)
    {
        var texto = valores[variable];
        return string.IsNullOrWhiteSpace(texto)
            ? valores.GetSection(seccion).Get<List<string>>() ?? []
            : [.. texto.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)];
    }
}
