namespace Quirofano.Api.Domain.Constantes;

public static class Mensajes
{
    public const string FaltanCredenciales = "Faltan client_id o client_secret.";
    public const string CredencialesInvalidas = "Las credenciales no son válidas.";
    public const string SinToken = "La petición necesita un token válido.";
    public const string DemasiadasPeticiones = "Se superó el límite de peticiones. Intenta más tarde.";
    public const string SinPermiso = "Tu rol no tiene permiso para esta acción.";
    public const string SolicitudInvalida = "El cuerpo de la petición no tiene el formato { \"data\": { \"type\", \"attributes\" } }.";
    public const string ClaveSalaInvalida = "La clave de la sala es obligatoria y admite hasta 10 caracteres.";
    public const string NombreSalaInvalido = "El nombre de la sala es obligatorio y admite hasta 80 caracteres.";
    public const string TipoSalaInvalido =
        "El tipo de sala debe ser GENERAL, TRAUMATOLOGIA_ORTOPEDIA, GINECOOBSTETRICIA o URGENCIAS.";
    public const string EstadoSalaInvalido =
        "El estado de la sala debe ser DISPONIBLE, EN_USO, EN_LIMPIEZA, EN_MANTENIMIENTO o FUERA_DE_SERVICIO.";

    /// <summary>{0}: la clave de la sala.</summary>
    public const string SalaDuplicada = "Ya existe una sala con la clave {0}.";

    /// <summary>{0}: la clave de la sala.</summary>
    public const string SalaNoEncontrada = "La sala {0} no existe.";

    public const string ModuloOrigenInvalido =
        "moduloOrigen debe ser CE, URG, PH o HOS, y el mismo módulo de la cuenta que manda la solicitud.";
    public const string FolioReferenciaInvalido = "folioReferencia es obligatorio y admite hasta 30 caracteres.";
    public const string PacienteRequerido = "pacienteUuid es obligatorio.";
    public const string ProcedimientoInvalido = "claveProcedimiento es obligatoria y debe existir en el catálogo de procedimientos.";
    public const string DiagnosticoInvalido = "diagnostico es obligatorio y admite hasta 500 caracteres.";
    public const string Cie10Invalido = "cie10 es obligatorio y admite hasta 10 caracteres.";
    public const string TipoCirugiaInvalido = "tipoCirugia debe ser ELECTIVA, URGENTE o EMERGENCIA.";
    public const string EdadPacienteInvalida = "edadPaciente debe estar entre 0 y 130, o ir en null si no se conoce.";
    public const string RequiereSangreRequerido = "requiereSangre es obligatorio.";
    public const string ComponenteSangreInvalido =
        "componenteSangre debe ser ERITROCITOS, PLASMA_FRESCO_CONGELADO, PLAQUETAS o CRIOPRECIPITADO.";
    public const string UnidadesSangreRequeridas = "La solicitud requiere sangre, pero no indica cuántas unidades.";
    public const string UnidadesSangreInvalidas = "unidadesSangre debe estar entre 1 y 20.";
    public const string SangreEstabilizacionInvalida =
        "Cada elemento de sangreEstabilizacion necesita folioBancoSangre (hasta 40 caracteres), un componente del catálogo de Banco de Sangre, solicitadas entre 1 y 20, y entregadas y pendientes de 0 o más.";
    public const string MotivoRechazoInvalido = "El motivo del rechazo es obligatorio y admite hasta 500 caracteres.";

    /// <summary>{0}: el folio de la solicitud.</summary>
    public const string SolicitudNoEncontrada = "La solicitud {0} no existe.";

    /// <summary>{0}: el folio; {1}: su estado.</summary>
    public const string SolicitudNoPendiente = "La solicitud {0} ya no está pendiente: está {1}.";

    public const string InicioProgramadoInvalido =
        "inicioProgramado es obligatorio, en hora local sin zona, y debe ser posterior a la hora actual.";

    /// <summary>{0}: la clave de la sala; {1}: el inicio; {2}: el fin.</summary>
    public const string SalaOcupada = "La sala {0} ya tiene una cirugía entre {1} y {2}.";

    public const string BancoSangreNoDisponible =
        "Banco de Sangre no respondió al pedido de sangre; la cirugía no se programó. Intenta más tarde.";
    public const string PisoNoDisponible =
        "Piso no respondió a la reserva de la cama; la cirugía no se programó. Intenta más tarde.";

    /// <summary>{0}: el folio de la cirugía.</summary>
    public const string CirugiaNoEncontrada = "La cirugía {0} no existe.";

    public const string FaseInvalida = "La fase debe ser ENTRADA, PAUSA_QUIRURGICA o SALIDA.";

    /// <summary>{0}: la fase; {1}: los puntos que faltan, separados por comas.</summary>
    public const string PuntosSinConfirmar = "La fase {0} no está completa; faltan por confirmar: {1}.";

    /// <summary>{0}: la fase; {1}: la fase anterior.</summary>
    public const string FaseAnteriorPendiente = "No se puede registrar {0} sin registrar antes {1}.";

    /// <summary>{0}: la fase; {1}: el folio de la cirugía.</summary>
    public const string FaseYaRegistrada = "La fase {0} ya está registrada en la cirugía {1}.";

    /// <summary>{0}: el folio de la cirugía; {1}: su estado.</summary>
    public const string EstadoCirugiaInvalido = "La cirugía {0} está {1}; en ese estado no se permite esta acción.";

    public const string ConteoInvalido =
        "El conteo necesita gasas e instrumental entregados y contados entre 0 y 1000, y el instrumental no utilizado no puede ser mayor que el entregado.";

    /// <summary>{0}: el folio de la cirugía.</summary>
    public const string SalidaPendiente = "La cirugía {0} no se puede terminar sin registrar la salida de la lista de cirugía segura.";

    /// <summary>{0}: el folio de la cirugía.</summary>
    public const string CuentaIncorrecta =
        "La cirugía {0} no se puede terminar: falta el conteo o la cuenta de gasas e instrumental no coincide.";

    public const string PersonalUuidInvalido = "personalUuid es obligatorio y debe ser un UUID.";

    public const string RolEquipoInvalido =
        "El rol debe ser CIRUJANO, AYUDANTE, ANESTESIOLOGO, INSTRUMENTISTA, CIRCULANTE, RESIDENTE o PERFUSIONISTA.";

    /// <summary>{0}: la persona; {1}: el rol; {2}: el folio de la cirugía.</summary>
    public const string IntegranteDuplicado = "La persona {0} ya está como {1} en la cirugía {2}.";

    /// <summary>{0}: la persona; {1}: el folio de la otra cirugía; {2} y {3}: su inicio y su fin.</summary>
    public const string PersonalNoDisponible = "La persona {0} ya está en la cirugía {1}, de {2} a {3}.";

    /// <summary>{0}: la persona.</summary>
    public const string PersonalNoEncontrado = "Trabajo Social no tiene registrada a la persona {0}.";

    /// <summary>{0}: la persona.</summary>
    public const string PersonalInactivo = "La persona {0} no está activa en Trabajo Social.";

    public const string TrabajoSocialNoDisponible = "Trabajo Social no respondió; no se asignó a la persona. Intenta más tarde.";

    /// <summary>{0}: el usuario.</summary>
    public const string EncargadoInvalido =
        "El usuario {0} no es una cuenta activa de enfermería quirúrgica o de anestesiología.";

    /// <summary>{0}: el folio de la cirugía.</summary>
    public const string EncargadoNoAsignado = "La cirugía {0} no tiene encargado de la verificación preoperatoria.";

    /// <summary>{0}: el folio de la cirugía.</summary>
    public const string NoEsEncargado = "Solo el encargado asignado registra la verificación preoperatoria de la cirugía {0}.";

    /// <summary>{0}: los puntos sin contestar o que no existen, separados por comas.</summary>
    public const string PuntosSinContestar = "La verificación debe contestar todos sus puntos; revisa: {0}.";

    /// <summary>{0}: los puntos no cumplidos, separados por comas.</summary>
    public const string MotivoNoApta = "Verificación preoperatoria no apta. Puntos no cumplidos: {0}.";

    public const string TipoAnestesiaInvalido = "El tipo de anestesia debe ser GENERAL, REGIONAL, LOCAL o SEDACION.";

    public const string IndicacionesInvalidas =
        "Las indicaciones postoperatorias son obligatorias y no pueden pasar de 500 caracteres.";

    /// <summary>{0}: la persona; {1}: el folio de la cirugía.</summary>
    public const string EntregadoPorInvalido = "La persona {0} no es circulante del equipo de la cirugía {1}.";

    public const string EntregadoPorObligatorio = "Falta la circulante que entrega al paciente.";

    /// <summary>{0}: el folio de la cirugía.</summary>
    public const string PacienteYaEntregado = "El paciente de la cirugía {0} ya se entregó a Piso.";

    /// <summary>{0}: el folio de la cirugía.</summary>
    public const string ReservaCamaNoEncontrada = "Piso no tiene la reserva de cama de la cirugía {0}; no se entregó al paciente.";

    /// <summary>{0}: el folio de la cirugía.</summary>
    public const string ReservaCamaRechazada = "Piso rechazó la reserva de cama de la cirugía {0}; no se entregó al paciente.";

    public const string AsaInvalida = "La clasificación ASA debe ser de 1 a 6.";

    public const string HoraInicioObligatoria = "La hora de inicio de la anestesia es obligatoria.";

    public const string HoraFinInvalida = "La hora de fin no puede ser anterior a la hora de inicio.";

    public const string MedicamentoInvalido =
        "Cada medicamento lleva nombre (hasta 100 caracteres), dosis (hasta 50) y vía (hasta 30).";

    public const string EventoInvalido = "Cada evento lleva su hora y una descripción de hasta 500 caracteres.";

    public const string AnestesiologoObligatorio = "Falta el anestesiólogo que registra.";

    /// <summary>{0}: la persona; {1}: el folio de la cirugía.</summary>
    public const string AnestesiologoInvalido = "La persona {0} no es anestesiólogo del equipo de la cirugía {1}.";

    /// <summary>{0}: el folio de la cirugía.</summary>
    public const string AnestesiaYaRegistrada = "La cirugía {0} ya tiene su registro anestésico.";

    public const string ExpedienteNoRecibio =
        "Expediente Clínico no recibió la nota anestésica; no se registró. Intenta más tarde.";

    public const string ExpedienteNoRecibioNota =
        "Expediente Clínico no recibió la nota postoperatoria; no se registró. Intenta más tarde.";

    public const string FaltaProcedimientoRealizado = "Falta el procedimiento realizado.";

    public const string FaltanHallazgos = "Faltan los hallazgos.";

    public const string FaltaSangrado = "Falta el sangrado en mililitros.";

    public const string FaltanComplicaciones = "Faltan las complicaciones; si no hubo, escribe Ninguna.";

    public const string FaltaCirujano = "Falta el cirujano que firma la nota.";

    public const string NotaTextoLargo =
        "El procedimiento realizado admite hasta 150 caracteres, los hallazgos hasta 1000 y las complicaciones hasta 500.";

    public const string SangradoInvalido = "El sangrado debe ser de 0 a 20000 mililitros.";

    public const string PiezaInvalida = "Cada pieza enviada a patología lleva una descripción de hasta 200 caracteres.";

    /// <summary>{0}: la persona; {1}: el folio de la cirugía.</summary>
    public const string CirujanoInvalido = "La persona {0} no es cirujano del equipo de la cirugía {1}.";

    /// <summary>{0}: el folio de la cirugía.</summary>
    public const string NotaYaRegistrada = "La cirugía {0} ya tiene su nota postoperatoria.";

    public const string MotivoInvalido =
        "El motivo es obligatorio y debe ser uno del catálogo: PACIENTE_NO_APTO, PACIENTE_NO_SE_PRESENTO, SOLICITUD_DEL_PACIENTE, "
        + "DECISION_MEDICA, FALTA_DE_SANGRE, FALTA_DE_INSUMOS, FALTA_DE_PERSONAL, SALA_NO_DISPONIBLE o EMERGENCIA.";

    /// <summary>{0}: el folio de la cirugía.</summary>
    public const string SangreSinReserva =
        "La cirugía {0} no tiene reserva de sangre en Banco de Sangre; el pedido urgente se agrega a esa reserva.";

    public const string UnidadesPedidoInvalidas = "Las unidades son obligatorias y deben ir de 1 a 20.";

    public const string EstudioImagenInvalido = "El estudio debe ser FLUOROSCOPIA o RADIOGRAFIA_PORTATIL.";

    public const string IndicacionesEstudioInvalidas =
        "Las indicaciones del estudio son obligatorias y no pueden pasar de 250 caracteres.";

    public const string FaltaCirujanoEstudio = "Falta el cirujano que pide el estudio.";

    /// <summary>{0}: la persona; {1}: el folio de la cirugía.</summary>
    public const string CirujanoEstudioInvalido = "La persona {0} no es cirujano del equipo de la cirugía {1}.";

    /// <summary>{0}: el folio de Imagenología; {1}: el folio de la cirugía.</summary>
    public const string EstudioImagenNoEncontrado = "El estudio {0} no se pidió para la cirugía {1}.";

    public const string ImagenologiaNoRecibio = "Imagenología no recibió el pedido del estudio; no se registró. Intenta más tarde.";

    public const string ImagenologiaNoRespondio = "Imagenología no respondió; no se pudo confirmar el estudio. Intenta más tarde.";

    public const string TipoAccionBitacoraInvalido =
        "El tipo debe ser LIMPIEZA_RUTINA, LIMPIEZA_A_FONDO, FIN_LIMPIEZA, ESTERILIZACION, MANTENIMIENTO_EQUIPO, FALLA_EQUIPO o FIN_MANTENIMIENTO.";

    public const string FaltaSalaBitacora = "La limpieza necesita la clave de la sala, de hasta 10 caracteres.";

    public const string FaltaArticuloBitacora = "La acción necesita la clave del artículo de Almacén, de hasta 30 caracteres.";

    public const string NumeroInventarioInvalido = "El número de inventario debe tener el formato INV-ALM-000001.";

    public const string ObservacionesBitacoraInvalidas = "Las observaciones no pueden pasar de 200 caracteres.";

    public const string RolNoRegistraAccion = "El rol {0} no registra acciones de tipo {1}.";

    public const string ArticuloTipoInvalido = "El artículo {0} es de tipo {1} en Almacén; la acción {2} necesita uno de tipo {3}.";

    public const string AlmacenNoRespondioArticulo = "Almacén no respondió; no se pudo validar el artículo y no se registró la acción.";

    public const string SalaEnUso = "La sala {0} está en uso: no se puede registrar su limpieza.";

    public const string EstadoSalaNoPermiteAccion = "La sala {0} está {1}: no admite la acción {2}.";

    public const string EstadoEquipoNoPermiteAccion = "El equipo {0} está {1}: no admite la acción {2}.";

    public const string EquipoDeOtroArticulo = "El equipo {0} es del artículo {1}, no de {2}.";

    public const string FiltroEquipoInvalido = "El equipo no puede pasar de 30 caracteres.";

    public const string FiltroTipoBitacoraInvalido = TipoAccionBitacoraInvalido;

    public const string FaltaSolicitanteRequisicion = "Falta el solicitanteUuid de quien pide la reposición.";

    public const string RequisicionSinArticulos = "El pedido necesita entre 1 y 50 artículos.";

    public const string ArticuloRequisicionInvalido = "Cada artículo necesita su clave de hasta 30 caracteres y su unidad de hasta 15.";

    public const string CantidadRequisicionInvalida = "La cantidad de cada artículo debe ser mayor a 0 y no pasar de 9999.";

    public const string ArticuloRequisicionRepetido = "Un artículo no puede ir dos veces en el mismo pedido.";

    public const string ArticuloRequisicionNoEncontrado = "Almacén no tiene alguno de los artículos del pedido.";

    public const string AlmacenNoRecibioRequisicion = "Almacén no recibió el pedido; no se registró.";

    public const string FaltaAnestesiologoPedido = "Falta el anestesiólogo que pide los medicamentos.";

    public const string PedidoSinMedicamentos = "El pedido necesita entre 1 y 50 medicamentos.";

    public const string MedicamentoPedidoInvalido =
        "Cada medicamento necesita su clave y su vía de hasta 30 caracteres y su dosis de hasta 50.";

    public const string CantidadMedicamentoInvalida = "La cantidad de cada medicamento debe ser mayor a 0 y no pasar de 9999.";

    public const string FarmaciaNoRecibio = "Farmacia no recibió el pedido; no se registró.";

    public const string TipoIncidenciaInvalido =
        "El tipo debe ser EVENTO_ADVERSO, EVENTO_CENTINELA, CUASIFALLA, FALLA_EQUIPO, SUSPENSION u OTRA.";

    public const string DescripcionIncidenciaInvalida = "La descripción es obligatoria y no puede pasar de 500 caracteres.";

    public const string FechaIncidenciaInvalida =
        "fechaHora es obligatoria, en hora local sin zona, y no puede ser posterior a la hora actual.";

    public const string FaltaAutorIncidencia = "Falta quién reporta la incidencia.";

    public const string AutorIncidenciaFueraDelEquipo = "La persona {0} no es parte del equipo de la cirugía {1}.";

    public const string ExpedienteNoRecibioIncidencia = "Expediente Clínico no recibió la incidencia; no se registró.";

    public const string FechaInvalida = "La fecha es obligatoria y debe ir como yyyy-MM-dd.";

    public const string RangoFechasInvalido =
        "desde y hasta son obligatorias, van como yyyy-MM-ddTHH:mm:ss y desde no puede ser posterior a hasta.";

    public const string FiltroSalaInvalido = "La clave de la sala no puede pasar de 10 caracteres.";

    public const string FiltroEstadoInvalido =
        "El estado debe ser PROGRAMADA, EN_PREPARACION, EN_CURSO, TERMINADA, SUSPENDIDA o CANCELADA.";

    public const string TipoConsumoInvalido = "El tipo de consumo debe ser MATERIAL, MEDICAMENTO o SANGRE.";

    public const string CantidadConsumoInvalida = "La cantidad es obligatoria y debe ir de 1 a 999.";

    public const string ClaveArticuloInvalida = "La clave del artículo es obligatoria y no puede pasar de 30 caracteres.";

    public const string DescripcionMedicamentoInvalida = "El medicamento es obligatorio y no puede pasar de 100 caracteres.";

    public const string FolioEntregaInvalido = "El folio de entrega de la unidad es obligatorio y no puede pasar de 40 caracteres.";

    public const string UnidadUidInvalido = "El UID de la unidad de sangre es obligatorio.";

    public const string CantidadSangreInvalida = "Cada unidad de sangre se registra por separado: la cantidad es 1.";

    public const string FaltaCirculanteConsumo = "Falta la circulante que registra el consumo.";

    /// <summary>{0}: la persona; {1}: el folio de la cirugía.</summary>
    public const string CirculanteConsumoInvalido = "La persona {0} no es circulante del equipo de la cirugía {1}.";

    /// <summary>{0}: la clave del artículo.</summary>
    public const string ArticuloNoEncontrado = "El artículo {0} no existe en Almacén.";

    /// <summary>{0}: el UID de la unidad; {1}: el folio de entrega.</summary>
    public const string UnidadSangreRechazada = "Banco de Sangre no reconoce la unidad {0} en la entrega {1}.";

    /// <summary>{0}: el UID de la unidad.</summary>
    public const string UnidadSangreYaRegistrada = "La unidad {0} ya se registró como usada.";

    public const string AlmacenNoRecibioConsumo = "Almacén no recibió el aviso del material; no se registró. Intenta más tarde.";

    public const string BancoSangreNoRecibioConsumo = "Banco de Sangre no recibió el aviso de la unidad; no se registró. Intenta más tarde.";

    public const string BancoSangreNoRecibioPedido =
        "Banco de Sangre no recibió el pedido urgente de sangre; no se registró. Intenta más tarde.";

    public const string BancoSangreNoLibero =
        "Banco de Sangre no confirmó que liberó la sangre de la cirugía; no se hizo el cambio. Intenta más tarde.";

    public const string PisoNoRecibio = "Piso no respondió a la entrega; no se registró. Intenta más tarde.";

    /// <summary>{0}: los módulos que no respondieron, separados por comas.</summary>
    public const string MotivoNoVerificado = "No se pudo verificar: no respondió {0}.";

    /// <summary>{0}: el folio de la otra solicitud; {1}: su estado.</summary>
    public const string Empalme = "El paciente ya tiene la solicitud {0} en estado {1}.";
}
