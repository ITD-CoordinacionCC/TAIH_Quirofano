using System.Globalization;
using Quirofano.Api.Domain.Constantes;
using Quirofano.Api.Domain.dtos.requests;
using Quirofano.Api.Domain.dtos.responses;
using Quirofano.Api.Domain.Entidades;
using Quirofano.Api.Domain.POCOS;
using Quirofano.Api.Presenters.Resultados;

namespace Quirofano.Api.Presenters.Commands;

/// <summary>Reglas del pedido de medicamentos a Farmacia (QX-22).</summary>
public static class ReglasMedicamentos
{
    /// <summary>QX-22.2: quien pide, de 1 a 50 medicamentos con clave, dosis, vía y una cantidad mayor a 0.</summary>
    public static List<ErrorResultado> Validar(PedirMedicamentosRequest datos)
    {
        var medicamentos = datos.Medicamentos ?? [];
        var reglas = new List<(bool Falla, string Mensaje)>
        {
            (datos.AnestesiologoUuid is null, Mensajes.FaltaAnestesiologoPedido),
            (medicamentos.Count is 0 or > DespachosFarmacia.MedicamentosMaximos, Mensajes.PedidoSinMedicamentos),
            (!medicamentos.TrueForAll(DatosCompletos), Mensajes.MedicamentoPedidoInvalido),
            (medicamentos.Exists(m => m is not null && m.Cantidad is not (> 0 and <= DespachosFarmacia.CantidadMaxima)), Mensajes.CantidadMedicamentoInvalida),
        };
        return reglas.Where(r => r.Falla).Select(r => new ErrorResultado(CodigosError.PedidoMedicamentosInvalido, r.Mensaje)).ToList();
    }

    /// <summary>Se piden antes o durante la cirugía, por un anestesiólogo de su equipo; regresa null si todo está bien.</summary>
    public static Resultado<DespachoFarmaciaResponse>? ValidarCirugia(CirugiaParaDespacho cirugia, bool esAnestesiologo, Guid anestesiologo) =>
        (DespachosFarmacia.EstadosQuePermitenPedir.Contains(cirugia.Estado), esAnestesiologo) switch
        {
            (false, _) => ReglasCirugiaSegura.Falla<DespachoFarmaciaResponse>(
                TipoFalla.Conflicto, CodigosError.EstadoCirugiaInvalido, Mensajes.EstadoCirugiaInvalido, cirugia.Folio, cirugia.Estado),
            (_, false) => ReglasCirugiaSegura.Falla<DespachoFarmaciaResponse>(
                TipoFalla.Validacion, CodigosError.PedidoMedicamentosInvalido, Mensajes.AnestesiologoInvalido, anestesiologo, cirugia.Folio),
            _ => null,
        };

    public static PedidoFarmacia ParaFarmacia(CirugiaParaDespacho cirugia, PedirMedicamentosRequest datos, long numero, DateTime ahora) => new(
        string.Create(CultureInfo.InvariantCulture, $"{DespachosFarmacia.PrefijoFolio}-{ahora.Year}-{numero:D6}"),
        cirugia.PacienteUuid,
        datos.AnestesiologoUuid!.Value,
        cirugia.ClaveSala,
        cirugia.AlergiasValidadas,
        datos.Medicamentos!.ConvertAll(m => new MedicamentoPedido(
            m.ClaveMedicamento!.Trim(), m.Dosis!.Trim(), m.ViaAdministracion!.Trim(), m.Cantidad!.Value)));

    public static DespachoFarmaciaResponse ARespuesta(string folioCirugia, DespachoFarmacia despacho) => new(
        despacho.Clave,
        folioCirugia,
        despacho.FolioReferencia,
        despacho.FolioDespacho,
        despacho.EstadoFarmacia,
        despacho.AlergiasValidadas,
        despacho.SolicitadoEn,
        despacho.Medicamentos.ConvertAll(m => new MedicamentoDespachoResponse(m.ClaveMedicamento, m.Dosis, m.ViaAdministracion, m.Cantidad)));

    private static bool DatosCompletos(MedicamentoPedidoRequest? medicamento) =>
        medicamento is not null
        && Cabe(medicamento.ClaveMedicamento, MedicamentoDespacho.ColumnaClaveMedicamento.Tamano)
        && Cabe(medicamento.Dosis, MedicamentoDespacho.ColumnaDosis.Tamano)
        && Cabe(medicamento.ViaAdministracion, MedicamentoDespacho.ColumnaVia.Tamano);

    private static bool Cabe(string? texto, int tamano) => !string.IsNullOrWhiteSpace(texto) && texto.Trim().Length <= tamano;
}
