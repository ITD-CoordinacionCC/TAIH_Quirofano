using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Domain.dtos.requests;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Domain.Entidades;
using Quirofano.Api.Domain.POCOS;
using Quirofano.Api.Presenters.Resultados;

namespace Quirofano.Api.Presenters.Commands;

/// <summary>Reglas del registro anestésico (QX-08).</summary>
public static class ReglasAnestesia
{
    /// <summary>QX-08.2: tipo del catálogo, ASA de 1 a 6, hora de inicio y listas completas; regresa null si todo está bien.</summary>
    public static Resultado<RegistroAnestesicoResponse>? ValidarDatos(RegistrarAnestesiaRequest datos)
    {
        var reglas = new List<(bool Cumple, string Mensaje)>
        {
            (datos.TipoAnestesia is not null && Anestesia.Tipos.Contains(datos.TipoAnestesia), Mensajes.TipoAnestesiaInvalido),
            (datos.ClasificacionAsa is >= Anestesia.AsaMinima and <= Anestesia.AsaMaxima, Mensajes.AsaInvalida),
            (datos.HoraInicio is not null, Mensajes.HoraInicioObligatoria),
            (datos.HoraFin is null || datos.HoraInicio is null || datos.HoraFin >= datos.HoraInicio, Mensajes.HoraFinInvalida),
            (datos.AnestesiologoUuid is not null, Mensajes.AnestesiologoObligatorio),
            ((datos.Medicamentos ?? []).TrueForAll(MedicamentoValido), Mensajes.MedicamentoInvalido),
            ((datos.Eventos ?? []).TrueForAll(EventoValido), Mensajes.EventoInvalido),
        };
        var errores = reglas.Where(regla => !regla.Cumple)
            .Select(regla => new ErrorResultado(CodigosError.AnestesiaInvalida, regla.Mensaje))
            .ToList();
        return errores.Count == 0 ? null : Resultado<RegistroAnestesicoResponse>.Fallo(TipoFalla.Validacion, errores);
    }

    /// <summary>Se registra desde la preparación hasta que termina, por un anestesiólogo de su equipo.</summary>
    public static Resultado<RegistroAnestesicoResponse>? ValidarCirugia(CirugiaConPaciente cirugia, bool esAnestesiologo, Guid anestesiologo) =>
        (Anestesia.EstadosQuePermitenRegistrar.Contains(cirugia.Estado), esAnestesiologo) switch
        {
            (false, _) => ReglasCirugiaSegura.Falla<RegistroAnestesicoResponse>(
                TipoFalla.Conflicto, CodigosError.EstadoCirugiaInvalido, Mensajes.EstadoCirugiaInvalido, cirugia.Folio, cirugia.Estado),
            (_, false) => ReglasCirugiaSegura.Falla<RegistroAnestesicoResponse>(
                TipoFalla.Validacion, CodigosError.AnestesiaInvalida, Mensajes.AnestesiologoInvalido, anestesiologo, cirugia.Folio),
            _ => null,
        };

    public static RegistroAnestesicoResponse ARespuesta(
        string folio, RegistroAnestesico anestesia, List<MedicamentoAnestesia> medicamentos, List<EventoAnestesia> eventos) => new(
        folio,
        anestesia.TipoAnestesia,
        anestesia.ClasificacionAsa,
        anestesia.HoraInicio,
        anestesia.HoraFin,
        anestesia.AnestesiologoUuid,
        medicamentos.ConvertAll(m => new MedicamentoResponse(m.Nombre, m.Dosis, m.Via)),
        eventos.ConvertAll(e => new EventoResponse(e.Hora, e.Descripcion)),
        anestesia.FolioDocumento,
        anestesia.Responsable,
        anestesia.RegistradaEn);

    private static bool MedicamentoValido(MedicamentoRequest? medicamento) =>
        medicamento is not null
        && Cabe(medicamento.Nombre, MedicamentoAnestesia.ColumnaNombre.Tamano)
        && Cabe(medicamento.Dosis, MedicamentoAnestesia.ColumnaDosis.Tamano)
        && Cabe(medicamento.Via, MedicamentoAnestesia.ColumnaVia.Tamano);

    private static bool EventoValido(EventoRequest? evento) =>
        evento?.Hora is not null && Cabe(evento.Descripcion, EventoAnestesia.ColumnaDescripcion.Tamano);

    private static bool Cabe(string? texto, int tamano) => !string.IsNullOrWhiteSpace(texto) && texto.Trim().Length <= tamano;
}
