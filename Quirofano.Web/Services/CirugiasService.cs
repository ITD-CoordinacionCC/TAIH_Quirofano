using Quirofano.Web.Models;

namespace Quirofano.Web.Services;

/// <summary>
/// Cliente HTTP tipado de /api/interna/cirugias: equipo (QX-05), verificación preoperatoria
/// (QX-06), lista de cirugía segura, conteo y terminación (QX-07), registro anestésico (QX-08), nota
/// postoperatoria (QX-09), entrega a Piso (QX-13), reprogramación, suspensión o cancelación
/// (QX-04), sangre urgente (QX-11), estudios de imagen (QX-12), consumos
/// (QX-10), medicamentos a Farmacia (QX-22) e incidencias (QX-14) de la cirugía.
/// </summary>
public sealed class CirugiasService(HttpClient cliente) : ClienteApi(cliente)
{
    /// <summary>QX-19: la ficha de una cirugía.</summary>
    public Task<ResultadoApi<FichaCirugiaModel>> ConsultarFichaAsync(string folioCirugia, CancellationToken cancelacion) =>
        EnviarAsync<FichaCirugiaModel>(new HttpRequestMessage(HttpMethod.Get, $"{Ruta(folioCirugia)}/ficha"), cancelacion);

    public Task<ResultadoApi<ListaCirugiaSeguraModel>> ConsultarCirugiaSeguraAsync(string folioCirugia, CancellationToken cancelacion) =>
        EnviarAsync<ListaCirugiaSeguraModel>(new HttpRequestMessage(HttpMethod.Get, $"{Ruta(folioCirugia)}/cirugia-segura"), cancelacion);

    public Task<ResultadoApi<FaseRegistradaModel>> RegistrarFaseAsync(FaseForm fase, CancellationToken cancelacion) =>
        EnviarAsync<FaseRegistradaModel>(
            new HttpRequestMessage(HttpMethod.Post, $"{Ruta(fase.FolioCirugia)}/cirugia-segura/{Uri.EscapeDataString(fase.Fase)}")
            {
                Content = Cuerpo(Constantes.TipoFaseCirugiaSegura, new Fase(fase.Puntos)),
            },
            cancelacion);

    public Task<ResultadoApi<ConteoModel>> RegistrarConteoAsync(ConteoForm conteo, CancellationToken cancelacion) =>
        EnviarAsync<ConteoModel>(
            new HttpRequestMessage(HttpMethod.Put, $"{Ruta(conteo.FolioCirugia)}/conteo")
            {
                Content = Cuerpo(
                    Constantes.TipoConteoQuirurgico,
                    new Conteo(conteo.GasasEntregadas, conteo.GasasContadas, conteo.InstrumentalEntregado,
                        conteo.InstrumentalContado, conteo.InstrumentalNoUtilizado)),
            },
            cancelacion);

    public Task<ResultadoApi<CirugiaTerminadaModel>> TerminarAsync(string folioCirugia, CancellationToken cancelacion) =>
        EnviarAsync<CirugiaTerminadaModel>(new HttpRequestMessage(HttpMethod.Post, $"{Ruta(folioCirugia)}/terminacion"), cancelacion);

    public Task<ResultadoApi<List<IntegranteEquipoModel>>> ConsultarEquipoAsync(string folioCirugia, CancellationToken cancelacion) =>
        EnviarAsync<List<IntegranteEquipoModel>>(new HttpRequestMessage(HttpMethod.Get, $"{Ruta(folioCirugia)}/equipo"), cancelacion);

    public Task<ResultadoApi<IntegranteEquipoModel>> AsignarAsync(IntegranteForm integrante, CancellationToken cancelacion) =>
        EnviarAsync<IntegranteEquipoModel>(
            new HttpRequestMessage(HttpMethod.Post, $"{Ruta(integrante.FolioCirugia)}/equipo")
            {
                Content = Cuerpo(Constantes.TipoIntegranteEquipo, new Integrante(integrante.PersonalUuid, integrante.Rol)),
            },
            cancelacion);

    public Task<ResultadoApi<VerificacionCirugiaModel>> ConsultarVerificacionAsync(string folioCirugia, CancellationToken cancelacion) =>
        EnviarAsync<VerificacionCirugiaModel>(new HttpRequestMessage(HttpMethod.Get, $"{Ruta(folioCirugia)}/verificacion"), cancelacion);

    public Task<ResultadoApi<EncargadoModel>> AsignarEncargadoAsync(EncargadoForm encargado, CancellationToken cancelacion) =>
        EnviarAsync<EncargadoModel>(
            new HttpRequestMessage(HttpMethod.Put, $"{Ruta(encargado.FolioCirugia)}/verificacion/encargado")
            {
                Content = Cuerpo(Constantes.TipoEncargadoVerificacion, new Encargado(encargado.PersonalUuid)),
            },
            cancelacion);

    public Task<ResultadoApi<VerificacionResultadoModel>> RegistrarVerificacionAsync(VerificacionForm verificacion, CancellationToken cancelacion) =>
        EnviarAsync<VerificacionResultadoModel>(
            new HttpRequestMessage(HttpMethod.Post, $"{Ruta(verificacion.FolioCirugia)}/verificacion")
            {
                Content = Cuerpo(
                    Constantes.TipoVerificacionPreoperatoria,
                    new PuntosContestados(verificacion.Respuestas.Select(r => new Respuesta(r.Key, r.Value)).ToList())),
            },
            cancelacion);

    public Task<ResultadoApi<EntregaCirugiaModel>> ConsultarEntregaAsync(string folioCirugia, CancellationToken cancelacion) =>
        EnviarAsync<EntregaCirugiaModel>(new HttpRequestMessage(HttpMethod.Get, $"{Ruta(folioCirugia)}/entrega"), cancelacion);

    public Task<ResultadoApi<EntregaModel>> EntregarAsync(EntregaForm entrega, CancellationToken cancelacion) =>
        EnviarAsync<EntregaModel>(
            new HttpRequestMessage(HttpMethod.Post, $"{Ruta(entrega.FolioCirugia)}/entrega")
            {
                Content = Cuerpo(
                    Constantes.TipoEntregaRecuperacion,
                    new Entrega(entrega.TipoAnestesia, entrega.IndicacionesPostoperatorias, entrega.EntregadoPorUuid)),
            },
            cancelacion);

    public Task<ResultadoApi<AnestesiaCirugiaModel>> ConsultarAnestesiaAsync(string folioCirugia, CancellationToken cancelacion) =>
        EnviarAsync<AnestesiaCirugiaModel>(new HttpRequestMessage(HttpMethod.Get, $"{Ruta(folioCirugia)}/anestesia"), cancelacion);

    /// <summary>Los renglones vacíos de medicamentos y eventos no se envían.</summary>
    public Task<ResultadoApi<RegistroAnestesicoModel>> RegistrarAnestesiaAsync(AnestesiaForm anestesia, CancellationToken cancelacion) =>
        EnviarAsync<RegistroAnestesicoModel>(
            new HttpRequestMessage(HttpMethod.Post, $"{Ruta(anestesia.FolioCirugia)}/anestesia")
            {
                Content = Cuerpo(
                    Constantes.TipoRegistroAnestesico,
                    new Anestesia(
                        anestesia.TipoAnestesia,
                        anestesia.ClasificacionAsa,
                        anestesia.HoraInicio,
                        anestesia.HoraFin,
                        anestesia.AnestesiologoUuid,
                        anestesia.Medicamentos.Where(m => !m.Vacio).Select(m => new Medicamento(m.Nombre, m.Dosis, m.Via)).ToList(),
                        anestesia.Eventos.Where(e => !e.Vacio).Select(e => new Evento(e.Hora, e.Descripcion)).ToList())),
            },
            cancelacion);

    public Task<ResultadoApi<NotaCirugiaModel>> ConsultarNotaAsync(string folioCirugia, CancellationToken cancelacion) =>
        EnviarAsync<NotaCirugiaModel>(new HttpRequestMessage(HttpMethod.Get, $"{Ruta(folioCirugia)}/nota-postoperatoria"), cancelacion);

    /// <summary>Las piezas vacías no se envían.</summary>
    public Task<ResultadoApi<NotaPostoperatoriaModel>> RegistrarNotaAsync(NotaPostoperatoriaForm nota, CancellationToken cancelacion) =>
        EnviarAsync<NotaPostoperatoriaModel>(
            new HttpRequestMessage(HttpMethod.Post, $"{Ruta(nota.FolioCirugia)}/nota-postoperatoria")
            {
                Content = Cuerpo(
                    Constantes.TipoNotaPostoperatoria,
                    new Nota(
                        nota.ProcedimientoRealizado,
                        nota.Hallazgos,
                        nota.SangradoMl,
                        nota.Complicaciones,
                        nota.PiezasPatologia.Where(pieza => !string.IsNullOrWhiteSpace(pieza)).ToList(),
                        nota.CirujanoUuid)),
            },
            cancelacion);

    public Task<ResultadoApi<ProgramacionCirugiaModel>> ConsultarProgramacionAsync(string folioCirugia, CancellationToken cancelacion) =>
        EnviarAsync<ProgramacionCirugiaModel>(new HttpRequestMessage(HttpMethod.Get, $"{Ruta(folioCirugia)}/programacion"), cancelacion);

    public Task<ResultadoApi<ProgramacionCirugiaModel>> ReprogramarAsync(ReprogramacionForm reprogramacion, CancellationToken cancelacion) =>
        CambiarProgramacionAsync(
            reprogramacion.FolioCirugia,
            "reprogramacion",
            new Reprogramacion(reprogramacion.ClaveSala, reprogramacion.InicioProgramado, reprogramacion.Motivo),
            cancelacion);

    /// <summary>accion: "suspension" o "cancelacion".</summary>
    public Task<ResultadoApi<ProgramacionCirugiaModel>> DetenerAsync(MotivoForm motivo, string accion, CancellationToken cancelacion) =>
        CambiarProgramacionAsync(motivo.FolioCirugia, accion, new MotivoCambio(motivo.Motivo), cancelacion);

    private Task<ResultadoApi<ProgramacionCirugiaModel>> CambiarProgramacionAsync<T>(
        string folioCirugia, string accion, T atributos, CancellationToken cancelacion) =>
        EnviarAsync<ProgramacionCirugiaModel>(
            new HttpRequestMessage(HttpMethod.Post, $"{Ruta(folioCirugia)}/{accion}")
            {
                Content = Cuerpo(Constantes.TipoProgramacionCirugia, atributos),
            },
            cancelacion);

    /// <summary>QX-19.1: sin fecha, la API da el programa de hoy. Los filtros van escapados en el query string.</summary>
    public Task<ResultadoApi<ProgramaQuirurgicoModel>> ConsultarProgramaAsync(
        string? fecha, string? claveSala, string? estado, CancellationToken cancelacion)
    {
        var filtros = new List<(string Nombre, string? Valor)> { ("fecha", fecha), ("claveSala", claveSala), ("estado", estado) }
            .Where(f => !string.IsNullOrWhiteSpace(f.Valor))
            .Select(f => $"{f.Nombre}={Uri.EscapeDataString(f.Valor!)}")
            .ToList();
        var consulta = filtros.Count == 0 ? string.Empty : "?" + string.Join('&', filtros);
        return EnviarAsync<ProgramaQuirurgicoModel>(new HttpRequestMessage(HttpMethod.Get, $"{Constantes.RutaPrograma}{consulta}"), cancelacion);
    }

    public Task<ResultadoApi<ConsumosCirugiaModel>> ConsultarConsumosAsync(string folioCirugia, CancellationToken cancelacion) =>
        EnviarAsync<ConsumosCirugiaModel>(new HttpRequestMessage(HttpMethod.Get, $"{Ruta(folioCirugia)}/consumos"), cancelacion);

    public Task<ResultadoApi<ConsumoModel>> RegistrarConsumoAsync(ConsumoForm consumo, CancellationToken cancelacion) =>
        EnviarAsync<ConsumoModel>(
            new HttpRequestMessage(HttpMethod.Post, $"{Ruta(consumo.FolioCirugia)}/consumos")
            {
                Content = Cuerpo(Constantes.TipoConsumo, new Consumo(
                    consumo.Tipo, consumo.ClaveArticulo, consumo.Descripcion, consumo.Cantidad, consumo.FolioEntrega, consumo.UnidadUid, consumo.CirculanteUuid)),
            },
            cancelacion);

    public Task<ResultadoApi<EstudiosImagenCirugiaModel>> ConsultarEstudiosImagenAsync(string folioCirugia, CancellationToken cancelacion) =>
        EnviarAsync<EstudiosImagenCirugiaModel>(new HttpRequestMessage(HttpMethod.Get, RutaEstudios(folioCirugia)), cancelacion);

    public Task<ResultadoApi<EstudioImagenModel>> PedirEstudioImagenAsync(EstudioImagenForm estudio, CancellationToken cancelacion) =>
        EnviarAsync<EstudioImagenModel>(
            new HttpRequestMessage(HttpMethod.Post, RutaEstudios(estudio.FolioCirugia))
            {
                Content = Cuerpo(Constantes.TipoEstudioImagen, new EstudioImagen(estudio.Estudio, estudio.Indicaciones, estudio.CirujanoUuid)),
            },
            cancelacion);

    public Task<ResultadoApi<ConfirmacionEstudioImagenModel>> ConfirmarEstudioImagenAsync(
        string folioCirugia, string folioImagenologia, CancellationToken cancelacion) =>
        EnviarAsync<ConfirmacionEstudioImagenModel>(
            new HttpRequestMessage(HttpMethod.Get, $"{RutaEstudios(folioCirugia)}/{Uri.EscapeDataString(folioImagenologia)}"), cancelacion);

    public Task<ResultadoApi<SangreCirugiaModel>> ConsultarSangreAsync(string folioCirugia, CancellationToken cancelacion) =>
        EnviarAsync<SangreCirugiaModel>(new HttpRequestMessage(HttpMethod.Get, $"{Ruta(folioCirugia)}/sangre"), cancelacion);

    public Task<ResultadoApi<PedidoSangreModel>> PedirSangreAsync(PedidoSangreForm pedido, CancellationToken cancelacion) =>
        EnviarAsync<PedidoSangreModel>(
            new HttpRequestMessage(HttpMethod.Post, $"{Ruta(pedido.FolioCirugia)}/sangre/adicionales")
            {
                Content = Cuerpo(Constantes.TipoPedidoSangre, new PedidoSangre(pedido.Componente, pedido.Unidades)),
            },
            cancelacion);

    /// <summary>QX-22.1: manda solo los renglones con algún dato.</summary>
    public Task<ResultadoApi<DespachoFarmaciaModel>> PedirMedicamentosAsync(PedidoMedicamentosForm pedido, CancellationToken cancelacion) =>
        EnviarAsync<DespachoFarmaciaModel>(
            new HttpRequestMessage(HttpMethod.Post, $"{Ruta(pedido.FolioCirugia!)}/medicamentos")
            {
                Content = Cuerpo(Constantes.TipoDespachoFarmacia, new PedidoMedicamentos(
                    pedido.AnestesiologoUuid,
                    pedido.Medicamentos.Where(m => !m.Vacio)
                        .Select(m => new MedicamentoPedidoModel(m.ClaveMedicamento, m.Dosis, m.ViaAdministracion, m.Cantidad))
                        .ToList())),
            },
            cancelacion);

    /// <summary>QX-14.1: registra una incidencia de la cirugía.</summary>
    public Task<ResultadoApi<IncidenciaModel>> RegistrarIncidenciaAsync(IncidenciaForm incidencia, CancellationToken cancelacion) =>
        EnviarAsync<IncidenciaModel>(
            new HttpRequestMessage(HttpMethod.Post, $"{Ruta(incidencia.FolioCirugia!)}/incidencias")
            {
                Content = Cuerpo(Constantes.TipoIncidencia, new Incidencia(
                    incidencia.Tipo, incidencia.Descripcion, incidencia.FechaHora, incidencia.AutorUuid)),
            },
            cancelacion);

    private static string RutaEstudios(string folioCirugia) => $"{Ruta(folioCirugia)}/estudios-imagen";

    private static string Ruta(string folioCirugia) => $"{Constantes.RutaCirugias}/{Uri.EscapeDataString(folioCirugia)}";

    private sealed record Fase(List<string> PuntosConfirmados);

    private sealed record Integrante(Guid? PersonalUuid, string Rol);

    private sealed record Encargado(string PersonalUuid);

    private sealed record Consumo(
        string? Tipo, string? ClaveArticulo, string? Descripcion, int? Cantidad, string? FolioEntrega, Guid? UnidadUid, Guid? CirculanteUuid);

    private sealed record EstudioImagen(string? Estudio, string? Indicaciones, Guid? CirujanoUuid);

    private sealed record PedidoSangre(string? Componente, int? Unidades);

    private sealed record Incidencia(string? Tipo, string? Descripcion, DateTime? FechaHora, Guid? AutorUuid);

    private sealed record PedidoMedicamentos(Guid? AnestesiologoUuid, List<MedicamentoPedidoModel> Medicamentos);

    private sealed record Reprogramacion(string? ClaveSala, DateTime? InicioProgramado, string? Motivo);

    private sealed record MotivoCambio(string? Motivo);

    private sealed record Nota(
        string? ProcedimientoRealizado,
        string? Hallazgos,
        int? SangradoMl,
        string? Complicaciones,
        List<string?> PiezasPatologia,
        Guid? CirujanoUuid);

    private sealed record Anestesia(
        string TipoAnestesia,
        int? ClasificacionAsa,
        DateTime? HoraInicio,
        DateTime? HoraFin,
        Guid? AnestesiologoUuid,
        List<Medicamento> Medicamentos,
        List<Evento> Eventos);

    private sealed record Medicamento(string? Nombre, string? Dosis, string? Via);

    private sealed record Evento(DateTime? Hora, string? Descripcion);

    private sealed record Entrega(string TipoAnestesia, string IndicacionesPostoperatorias, Guid? EntregadoPorUuid);

    private sealed record PuntosContestados(List<Respuesta> Respuestas);

    private sealed record Respuesta(string Punto, bool? Cumplido);

    private sealed record Conteo(
        int? GasasEntregadas, int? GasasContadas, int? InstrumentalEntregado, int? InstrumentalContado, int? InstrumentalNoUtilizado);
}
