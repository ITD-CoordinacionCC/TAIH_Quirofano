using System.Globalization;
using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Domain.dtos.requests;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Domain.Entidades;
using Quirofano.Api.Domain.POCOS;
using Quirofano.Api.Presenters.Resultados;

namespace Quirofano.Api.Presenters.Commands;

/// <summary>Reglas del equipo quirúrgico (QX-05).</summary>
public static class ReglasEquipo
{
    private const string FormatoHora = "yyyy-MM-dd HH:mm";

    /// <summary>QX-05.4: la persona va con su UUID y el rol es uno de los del equipo.</summary>
    public static Resultado<IntegranteEquipoResponse>? Validar(AsignarIntegranteRequest datos) =>
        (datos.PersonalUuid is null || datos.PersonalUuid == Guid.Empty, RolesEquipo.Todos.Contains(datos.Rol ?? string.Empty)) switch
        {
            (true, _) => Falla(TipoFalla.Validacion, CodigosError.PersonalUuidInvalido, Mensajes.PersonalUuidInvalido),
            (_, false) => Falla(TipoFalla.Validacion, CodigosError.RolEquipoInvalido, Mensajes.RolEquipoInvalido),
            _ => null,
        };

    /// <summary>La cirugía está en un estado que permite cambiar su equipo (QX-C.4).</summary>
    public static Resultado<IntegranteEquipoResponse>? ValidarEstado(CirugiaEnQuirofano cirugia) =>
        RolesEquipo.EstadosQuePermitenAsignar.Contains(cirugia.Estado)
            ? null
            : ReglasCirugiaSegura.EstadoInvalido<IntegranteEquipoResponse>(cirugia);

    /// <summary>QX-05.5: la misma persona no se repite con el mismo rol.</summary>
    public static Resultado<IntegranteEquipoResponse>? ValidarDuplicado(
        CirugiaEnQuirofano cirugia, List<EquipoQuirurgico> equipo, Guid personalUuid, string rol) =>
        equipo.Exists(integrante => integrante.PersonalUuid == personalUuid && integrante.Rol == rol)
            ? Falla(TipoFalla.Duplicado, CodigosError.IntegranteDuplicado, Mensajes.IntegranteDuplicado, personalUuid, rol, cirugia.Folio)
            : null;

    /// <summary>QX-05.3: nadie puede estar en otra cirugía al mismo tiempo.</summary>
    public static Resultado<IntegranteEquipoResponse> NoDisponible(Guid personalUuid, EmpalmePersonal empalme) =>
        Falla(TipoFalla.Conflicto, CodigosError.PersonalNoDisponible, Mensajes.PersonalNoDisponible, personalUuid, empalme.Folio,
            empalme.InicioProgramado.ToString(FormatoHora, CultureInfo.InvariantCulture),
            empalme.FinProgramado.ToString(FormatoHora, CultureInfo.InvariantCulture));

    /// <summary>
    /// QX-05.2: Trabajo Social debe conocer a la persona y tenerla activa. Si no respondió, 503.
    /// Regresa null si se puede asignar.
    /// </summary>
    public static Resultado<IntegranteEquipoResponse>? ValidarPersona(Guid personalUuid, RespuestaModulo<PersonaPersonal> respuesta) =>
        respuesta switch
        {
            { Respondio: false } => Falla(
                TipoFalla.ServicioExterno, CodigosError.TrabajoSocialNoDisponible, Mensajes.TrabajoSocialNoDisponible),
            { Valor: null } => Falla(TipoFalla.NoEncontrado, CodigosError.PersonalNoEncontrado, Mensajes.PersonalNoEncontrado, personalUuid),
            { Valor.Activo: false } => Falla(TipoFalla.Conflicto, CodigosError.PersonalInactivo, Mensajes.PersonalInactivo, personalUuid),
            _ => null,
        };

    /// <summary>El nombre que dio Trabajo Social, recortado al tamaño de la columna.</summary>
    public static string Nombre(PersonaPersonal persona)
    {
        var nombre = persona.NombreCompleto.Trim();
        return nombre.Length <= EquipoQuirurgico.ColumnaNombreCompleto.Tamano
            ? nombre
            : nombre[..EquipoQuirurgico.ColumnaNombreCompleto.Tamano];
    }

    public static IntegranteEquipoResponse ARespuesta(string folio, EquipoQuirurgico integrante) =>
        new(folio, integrante.PersonalUuid, integrante.Rol, integrante.NombreCompleto);

    private static Resultado<IntegranteEquipoResponse> Falla(TipoFalla tipo, string codigo, string formato, params object[] datos) =>
        ReglasCirugiaSegura.Falla<IntegranteEquipoResponse>(tipo, codigo, formato, datos);
}
