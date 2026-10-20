using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Linq;
using System.Web.Script.Serialization;

namespace AspxMvc.GestionTributaria
{
    public static class ProyeccionGastosStore
    {
        public sealed class Caso
        {
            public int Id { get; set; }
            public int ClienteId { get; set; }
            public string Cliente { get; set; }
            public string IdentificacionCliente { get; set; }
            public int? AnioFiscal { get; set; }
            public int EstadoProceso { get; set; }
            public string EstadoVenta { get; set; }
            public int AsignacionUsuario { get; set; }
            public int ServicioId { get; set; }
            public bool Disponible { get; set; }
            public bool Editable { get { return Disponible && (EstadoProceso == 2 || EstadoProceso == 6); } }
        }

        public sealed class Trabajador
        {
            public int Id { get; set; }
            public int CasoId { get; set; }
            public string TipoIdentificacion { get; set; }
            public string Identificacion { get; set; }
            public string Nombres { get; set; }
            public string Apellidos { get; set; }
            public string Ciudad { get; set; }
            public DateTime? FechaEntrega { get; set; }
            public decimal? IngresoEsteEmpleador { get; set; }
            public decimal? IngresoOtrosEmpleadores { get; set; }
            public decimal? TotalIngresos { get; set; }
            public decimal? GastoVivienda { get; set; }
            public decimal? GastoEducacionArteCultura { get; set; }
            public decimal? GastoSalud { get; set; }
            public decimal? GastoVestimenta { get; set; }
            public decimal? GastoAlimentacion { get; set; }
            public decimal? GastoTurismo { get; set; }
            public decimal? TotalGastos { get; set; }
            public bool? CondicionEspecial { get; set; }
            public int? NumeroCargas { get; set; }
            public int? ParametroId { get; set; }
            public decimal? CanastaAplicada { get; set; }
            public decimal? PorcentajeAplicado { get; set; }
            public string CategoriaFactor { get; set; }
            public int? FactorAplicado { get; set; }
            public int? NumeroCanastas { get; set; }
            public decimal? LimiteGastos { get; set; }
            public decimal? BaseRebaja { get; set; }
            public decimal? RebajaProyectada { get; set; }
            public string OrigenIdentidad { get; set; }
            public int? OrigenIdClienteServicio { get; set; }
        }

        public sealed class Cabecera
        {
            public int AnioFiscal { get; set; }
            public string RucEmpleador { get; set; }
            public string NombreEmpleador { get; set; }
        }

        public sealed class Candidato
        {
            public int Id { get; set; }
            public int CasoOrigen { get; set; }
            public int? IdTrabajadorDestino { get; set; }
            public string TipoIdentificacion { get; set; }
            public string Identificacion { get; set; }
            public string Nombres { get; set; }
            public string Apellidos { get; set; }
            public int? NumeroCargas { get; set; }
            public decimal? IngresoEsteEmpleador { get; set; }
            public decimal? IngresoOtrosEmpleadores { get; set; }
            public bool? CondicionEspecial { get; set; }
            public decimal? GastoVivienda { get; set; }
            public decimal? GastoSalud { get; set; }
            public decimal? GastoEducacionArteCultura { get; set; }
            public decimal? GastoAlimentacion { get; set; }
            public decimal? GastoVestimenta { get; set; }
            public decimal? GastoTurismo { get; set; }
            public bool YaRegistrado { get; set; }
            public bool PuedeCompletar { get; set; }
        }

        private static SqlConnection Conexion()
        {
            var configuracion = ConfigurationManager.ConnectionStrings["DB_9AE444_facturacionAvConnectionString"];
            if (configuracion == null || string.IsNullOrWhiteSpace(configuracion.ConnectionString))
                throw new InvalidOperationException("No se encontró la conexión del CRM.");
            return new SqlConnection(configuracion.ConnectionString);
        }

        private static SqlCommand Comando(string sql, SqlConnection conexion, SqlTransaction transaccion = null)
        {
            return new SqlCommand(sql, conexion, transaccion);
        }

        private static void Parametro(SqlCommand cmd, string nombre, SqlDbType tipo, object valor, int longitud = 0)
        {
            var p = longitud == 0 ? cmd.Parameters.Add(nombre, tipo) : cmd.Parameters.Add(nombre, tipo, longitud);
            p.Value = valor ?? DBNull.Value;
        }

        private static string Texto(SqlDataReader r, string campo)
        {
            int i = r.GetOrdinal(campo);
            return r.IsDBNull(i) ? "" : Convert.ToString(r.GetValue(i), CultureInfo.InvariantCulture);
        }

        private static int? Entero(SqlDataReader r, string campo)
        {
            int i = r.GetOrdinal(campo);
            return r.IsDBNull(i) ? (int?)null : Convert.ToInt32(r.GetValue(i), CultureInfo.InvariantCulture);
        }

        private static decimal? DecimalNullable(SqlDataReader r, string campo)
        {
            int i = r.GetOrdinal(campo);
            return r.IsDBNull(i) ? (decimal?)null : Convert.ToDecimal(r.GetValue(i), CultureInfo.InvariantCulture);
        }

        private static bool? Booleano(SqlDataReader r, string campo)
        {
            int i = r.GetOrdinal(campo);
            return r.IsDBNull(i) ? (bool?)null : Convert.ToBoolean(r.GetValue(i), CultureInfo.InvariantCulture);
        }

        public static int? Anio(string valor)
        {
            int anio;
            return !string.IsNullOrWhiteSpace(valor) && valor.Trim().Length == 4 &&
                int.TryParse(valor.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out anio) &&
                anio >= 2000 && anio <= 2100 ? anio : (int?)null;
        }

        public static string TipoNormalizado(string tipo)
        {
            switch ((tipo ?? "").Trim().ToUpperInvariant())
            {
                case "C": case "CEDULA": case "CÉDULA": return "C";
                case "P": case "PASAPORTE": return "P";
                case "R": case "RUC": return "R";
                default: return null;
            }
        }

        public static string Clave(string tipo, string identificacion)
        {
            return (TipoNormalizado(tipo) ?? "") + "|" + (identificacion ?? "").Trim().ToUpperInvariant();
        }

        private static Caso LeerCaso(SqlDataReader r)
        {
            var caso = new Caso
            {
                Id = Convert.ToInt32(r["sec"]),
                ServicioId = Convert.ToInt32(r["idServicio"]),
                ClienteId = Entero(r, "idCliente") ?? 0,
                Cliente = Texto(r, "nombreRazonSocial"),
                IdentificacionCliente = Texto(r, "numeroIdentificacion"),
                AnioFiscal = Anio(Texto(r, "anio")),
                EstadoProceso = Entero(r, "estadoProceso") ?? 0,
                EstadoVenta = Texto(r, "estado"),
                AsignacionUsuario = Entero(r, "asignacionUsuario") ?? 0
            };
            caso.Disponible = !string.Equals(caso.EstadoVenta, "COTIZACION", StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(caso.EstadoVenta, "ELIMINADO", StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(Texto(r, "estadoEliminado"), "SI", StringComparison.OrdinalIgnoreCase);
            return caso;
        }

        private const string SqlCaso = @"SELECT v.sec,v.idServicio,v.idCliente,v.anio,v.estadoProceso,v.estado,
v.estadoEliminado,v.asignacionUsuario,c.nombreRazonSocial,c.numeroIdentificacion
FROM dbo.GTCLIENTESSERVICIOS v LEFT JOIN dbo.CLIENTES c ON c.codCliente=v.idCliente
WHERE v.sec=@caso";

        private static Caso ObtenerCaso(int id, SqlConnection cn, SqlTransaction tx = null, bool bloquear = false)
        {
            string sql = bloquear ? SqlCaso.Replace("dbo.GTCLIENTESSERVICIOS v", "dbo.GTCLIENTESSERVICIOS v WITH (UPDLOCK, HOLDLOCK)") : SqlCaso;
            using (var cmd = Comando(sql, cn, tx))
            {
                Parametro(cmd, "@caso", SqlDbType.Int, id);
                using (var r = cmd.ExecuteReader()) return r.Read() ? LeerCaso(r) : null;
            }
        }

        public static Caso ObtenerCaso(int id)
        {
            using (var cn = Conexion()) { cn.Open(); return ObtenerCaso(id, cn); }
        }

        public static Cabecera ObtenerCabecera(int id)
        {
            using (var cn = Conexion())
            {
                cn.Open();
                using (var cmd = Comando("SELECT AnioFiscal,RucEmpleador,NombreEmpleador FROM dbo.GTPROYECCIONGASTOS WHERE IdClienteServicio=@caso", cn))
                {
                    Parametro(cmd, "@caso", SqlDbType.Int, id);
                    using (var r = cmd.ExecuteReader())
                        return r.Read() ? new Cabecera { AnioFiscal = Convert.ToInt32(r["AnioFiscal"]), RucEmpleador = Texto(r, "RucEmpleador"), NombreEmpleador = Texto(r, "NombreEmpleador") } : null;
                }
            }
        }

        private static ProyeccionGastosMotor.Parametros LeerParametros(SqlDataReader r)
        {
            return new ProyeccionGastosMotor.Parametros
            {
                Id = Convert.ToInt32(r["Id"]), AnioFiscal = Convert.ToInt32(r["AnioFiscal"]), Version = Texto(r, "Version"),
                CanastaEnero = Convert.ToDecimal(r["CanastaEnero"]), PorcentajeRebaja = Convert.ToDecimal(r["PorcentajeRebaja"]),
                Factor0Cargas = Convert.ToInt32(r["Factor0Cargas"]), Factor1Carga = Convert.ToInt32(r["Factor1Carga"]),
                Factor2Cargas = Convert.ToInt32(r["Factor2Cargas"]), Factor3Cargas = Convert.ToInt32(r["Factor3Cargas"]),
                Factor4Cargas = Convert.ToInt32(r["Factor4Cargas"]), Factor5OMas = Convert.ToInt32(r["Factor5OMas"]),
                FactorCondicionEspecial = Convert.ToInt32(r["FactorCondicionEspecial"])
            };
        }

        private static ProyeccionGastosMotor.Parametros ObtenerParametros(int anio, SqlConnection cn, SqlTransaction tx = null)
        {
            using (var cmd = Comando(@"SELECT * FROM dbo.GTPROYECCIONGPARAMETRO
WHERE AnioFiscal=@anio AND Activo=1 AND VigenteDesde<=DATEFROMPARTS(@anio,12,31)
AND (VigenteHasta IS NULL OR VigenteHasta>DATEFROMPARTS(@anio,1,1))", cn, tx))
            {
                Parametro(cmd, "@anio", SqlDbType.Int, anio);
                using (var r = cmd.ExecuteReader()) return r.Read() ? LeerParametros(r) : null;
            }
        }

        public static ProyeccionGastosMotor.Parametros ObtenerParametros(int anio)
        {
            using (var cn = Conexion()) { cn.Open(); return ObtenerParametros(anio, cn); }
        }

        private static Trabajador LeerTrabajador(SqlDataReader r)
        {
            return new Trabajador
            {
                Id = Convert.ToInt32(r["Id"]), CasoId = Convert.ToInt32(r["IdClienteServicio"]),
                TipoIdentificacion = Texto(r, "TipoIdentificacion"), Identificacion = Texto(r, "Identificacion"),
                Nombres = Texto(r, "Nombres"), Apellidos = Texto(r, "Apellidos"), Ciudad = Texto(r, "Ciudad"),
                FechaEntrega = r.IsDBNull(r.GetOrdinal("FechaEntrega")) ? (DateTime?)null : Convert.ToDateTime(r["FechaEntrega"]),
                IngresoEsteEmpleador = DecimalNullable(r, "IngresoEsteEmpleador"), IngresoOtrosEmpleadores = DecimalNullable(r, "IngresoOtrosEmpleadores"),
                TotalIngresos = DecimalNullable(r, "TotalIngresos"), GastoVivienda = DecimalNullable(r, "GastoVivienda"),
                GastoEducacionArteCultura = DecimalNullable(r, "GastoEducacionArteCultura"), GastoSalud = DecimalNullable(r, "GastoSalud"),
                GastoVestimenta = DecimalNullable(r, "GastoVestimenta"), GastoAlimentacion = DecimalNullable(r, "GastoAlimentacion"),
                GastoTurismo = DecimalNullable(r, "GastoTurismo"), TotalGastos = DecimalNullable(r, "TotalGastos"),
                CondicionEspecial = Booleano(r, "CondicionEspecial"), NumeroCargas = Entero(r, "NumeroCargas"),
                ParametroId = Entero(r, "ParametroId"), CanastaAplicada = DecimalNullable(r, "CanastaAplicada"),
                PorcentajeAplicado = DecimalNullable(r, "PorcentajeAplicado"), CategoriaFactor = Texto(r, "CategoriaFactor"),
                FactorAplicado = Entero(r, "FactorAplicado"), NumeroCanastas = Entero(r, "NumeroCanastas"),
                LimiteGastos = DecimalNullable(r, "LimiteGastos"), BaseRebaja = DecimalNullable(r, "BaseRebaja"),
                RebajaProyectada = DecimalNullable(r, "RebajaProyectada"), OrigenIdentidad = Texto(r, "OrigenIdentidad"),
                OrigenIdClienteServicio = Entero(r, "OrigenIdClienteServicio")
            };
        }

        private static List<Trabajador> Listar(int caso, SqlConnection cn, SqlTransaction tx = null)
        {
            var lista = new List<Trabajador>();
            using (var cmd = Comando("SELECT * FROM dbo.GTPROYECCIONGASTOSTRABAJADOR WHERE IdClienteServicio=@caso ORDER BY Apellidos,Nombres,Id", cn, tx))
            {
                Parametro(cmd, "@caso", SqlDbType.Int, caso);
                using (var r = cmd.ExecuteReader()) while (r.Read()) lista.Add(LeerTrabajador(r));
            }
            return lista;
        }

        public static List<Trabajador> Listar(int caso)
        {
            using (var cn = Conexion()) { cn.Open(); return Listar(caso, cn); }
        }

        private static void ValidarAcceso(Caso caso, int usuarioId, int perfil, int servicio, bool editar)
        {
            if (caso == null || caso.ServicioId != servicio || caso.ClienteId <= 0 || !caso.Disponible)
                throw new InvalidOperationException("La venta no corresponde a esta gestión.");
            bool global = perfil == 1 || perfil == 7 || perfil == 13;
            if (!global && !((perfil == 4 || perfil == 10) && caso.AsignacionUsuario == usuarioId))
                throw new InvalidOperationException("No tiene acceso a este caso de Análisis.");
            if (editar && !caso.Editable)
                throw new InvalidOperationException("Este caso no está disponible para edición en Análisis.");
        }

        public static void ValidarAcceso(Caso caso, int usuarioId, int perfil, bool editar)
        {
            ValidarAcceso(caso, usuarioId, perfil, 97, editar);
        }

        private static string Ruc(string valor)
        {
            valor = (valor ?? "").Trim();
            if (valor.Length == 0) return null;
            if (valor.Length != 13 || valor.Any(c => c < '0' || c > '9'))
                throw new InvalidOperationException("El RUC del empleador debe contener 13 dígitos.");
            return valor;
        }

        private static string TextoLimitado(string valor, int maximo, string campo, bool requerido = false)
        {
            valor = (valor ?? "").Trim();
            if (requerido && valor.Length == 0) throw new InvalidOperationException("Ingrese " + campo + ".");
            if (valor.Length > maximo) throw new InvalidOperationException(campo + " supera el máximo de caracteres permitido.");
            return valor;
        }

        private static void ValidarTrabajador(Trabajador t)
        {
            t.TipoIdentificacion = TipoNormalizado(t.TipoIdentificacion);
            if (t.TipoIdentificacion == null) throw new InvalidOperationException("Seleccione un tipo de identificación válido.");
            t.Identificacion = TextoLimitado(t.Identificacion, 30, "la identificación", true).ToUpperInvariant();
            t.Nombres = TextoLimitado(t.Nombres, 120, "los nombres", true);
            t.Apellidos = TextoLimitado(t.Apellidos, 120, "los apellidos", true);
            t.Ciudad = TextoLimitado(t.Ciudad, 120, "la ciudad");
            if (t.NumeroCargas < 0) throw new InvalidOperationException("Las cargas no pueden ser negativas.");
            foreach (decimal? monto in new[] { t.IngresoEsteEmpleador,t.IngresoOtrosEmpleadores,t.GastoVivienda,
                t.GastoEducacionArteCultura,t.GastoSalud,t.GastoVestimenta,t.GastoAlimentacion,t.GastoTurismo })
                if (monto < 0) throw new InvalidOperationException("Los importes no pueden ser negativos.");
        }

        private static ProyeccionGastosMotor.Entrada Entrada(Trabajador t, int anio)
        {
            return new ProyeccionGastosMotor.Entrada
            {
                AnioFiscal = anio, IngresoEsteEmpleador = t.IngresoEsteEmpleador ?? 0m,
                IngresoOtrosEmpleadores = t.IngresoOtrosEmpleadores ?? 0m,
                GastoVivienda = t.GastoVivienda ?? 0m, GastoEducacionArteCultura = t.GastoEducacionArteCultura ?? 0m,
                GastoSalud = t.GastoSalud ?? 0m, GastoVestimenta = t.GastoVestimenta ?? 0m,
                GastoAlimentacion = t.GastoAlimentacion ?? 0m, GastoTurismo = t.GastoTurismo ?? 0m,
                NumeroCargas = t.NumeroCargas ?? 0, CondicionEspecial = t.CondicionEspecial ?? false
            };
        }

        private static void NormalizarOpcionales(Trabajador t)
        {
            t.IngresoEsteEmpleador = t.IngresoEsteEmpleador ?? 0m;
            t.IngresoOtrosEmpleadores = t.IngresoOtrosEmpleadores ?? 0m;
            t.GastoVivienda = t.GastoVivienda ?? 0m;
            t.GastoEducacionArteCultura = t.GastoEducacionArteCultura ?? 0m;
            t.GastoSalud = t.GastoSalud ?? 0m;
            t.GastoVestimenta = t.GastoVestimenta ?? 0m;
            t.GastoAlimentacion = t.GastoAlimentacion ?? 0m;
            t.GastoTurismo = t.GastoTurismo ?? 0m;
            t.NumeroCargas = t.NumeroCargas ?? 0;
            t.CondicionEspecial = t.CondicionEspecial ?? false;
        }

        private static void GuardarCabecera(int casoId, int anio, string ruc, string empleador, SqlConnection cn, SqlTransaction tx)
        {
            using (var cmd = Comando(@"IF EXISTS (SELECT 1 FROM dbo.GTPROYECCIONGASTOS WHERE IdClienteServicio=@caso)
BEGIN
    IF NOT EXISTS (SELECT 1 FROM dbo.GTPROYECCIONGASTOS WHERE IdClienteServicio=@caso AND AnioFiscal=@anio)
        THROW 51010, 'El año del formulario no coincide con el caso original.', 1;
    UPDATE dbo.GTPROYECCIONGASTOS SET RucEmpleador=@ruc,NombreEmpleador=@nombre,ActualizadoEn=SYSUTCDATETIME()
    WHERE IdClienteServicio=@caso;
END
ELSE INSERT dbo.GTPROYECCIONGASTOS(IdClienteServicio,AnioFiscal,RucEmpleador,NombreEmpleador)
VALUES(@caso,@anio,@ruc,@nombre);", cn, tx))
            {
                Parametro(cmd, "@caso", SqlDbType.Int, casoId);
                Parametro(cmd, "@anio", SqlDbType.Int, anio);
                Parametro(cmd, "@ruc", SqlDbType.VarChar, ruc, 13);
                Parametro(cmd, "@nombre", SqlDbType.NVarChar, empleador, 250);
                cmd.ExecuteNonQuery();
            }
        }

        public static int Guardar(int casoId, int usuarioId, int perfil, Trabajador t, string ruc, string empleador, bool calcular)
        {
            if (t == null) throw new InvalidOperationException("No se recibió el formulario del trabajador.");
            ValidarTrabajador(t);
            if (calcular) NormalizarOpcionales(t);
            ruc = Ruc(ruc);
            empleador = TextoLimitado(empleador, 250, "el nombre del empleador");
            using (var cn = Conexion())
            {
                cn.Open();
                using (var tx = cn.BeginTransaction())
                {
                    try
                    {
                        var caso = ObtenerCaso(casoId, cn, tx, true);
                        ValidarAcceso(caso, usuarioId, perfil, true);
                        if (!caso.AnioFiscal.HasValue)
                            throw new InvalidOperationException("Año fiscal no registrado en la gestión. No es posible guardar ni calcular hasta definir el ejercicio fiscal.");
                        var parametro = calcular ? ObtenerParametros(caso.AnioFiscal.Value, cn, tx) : null;
                        if (calcular && parametro == null)
                            throw new InvalidOperationException("No existe configuración vigente para Proyección de Gastos del ejercicio fiscal " + caso.AnioFiscal + ".");
                        var resultado = calcular ? ProyeccionGastosMotor.Calcular(Entrada(t, caso.AnioFiscal.Value), parametro) : null;
                        GuardarCabecera(casoId, caso.AnioFiscal.Value, ruc, empleador, cn, tx);

                        const string campos = @"TipoIdentificacion=@tipo,Identificacion=@ident,Nombres=@nombres,Apellidos=@apellidos,
Ciudad=@ciudad,FechaEntrega=@fecha,IngresoEsteEmpleador=@ingreso,IngresoOtrosEmpleadores=@otros,
TotalIngresos=@totalIngresos,GastoVivienda=@vivienda,GastoEducacionArteCultura=@educacion,GastoSalud=@salud,
GastoVestimenta=@vestimenta,GastoAlimentacion=@alimentacion,GastoTurismo=@turismo,TotalGastos=@totalGastos,
CondicionEspecial=@especial,NumeroCargas=@cargas,ParametroId=@parametro,CanastaAplicada=@canasta,
PorcentajeAplicado=@porcentaje,CategoriaFactor=@categoria,FactorAplicado=@factor,NumeroCanastas=@factor,
LimiteGastos=@limite,BaseRebaja=@base,RebajaProyectada=@rebaja,ActualizadoEn=SYSUTCDATETIME()";
                        string sql = t.Id > 0
                            ? "UPDATE dbo.GTPROYECCIONGASTOSTRABAJADOR SET " + campos + " WHERE Id=@id AND IdClienteServicio=@caso"
                            : "INSERT dbo.GTPROYECCIONGASTOSTRABAJADOR(IdClienteServicio,TipoIdentificacion,Identificacion,Nombres,Apellidos,Ciudad,FechaEntrega,IngresoEsteEmpleador,IngresoOtrosEmpleadores,TotalIngresos,GastoVivienda,GastoEducacionArteCultura,GastoSalud,GastoVestimenta,GastoAlimentacion,GastoTurismo,TotalGastos,CondicionEspecial,NumeroCargas,ParametroId,CanastaAplicada,PorcentajeAplicado,CategoriaFactor,FactorAplicado,NumeroCanastas,LimiteGastos,BaseRebaja,RebajaProyectada) " +
                              "VALUES(@caso,@tipo,@ident,@nombres,@apellidos,@ciudad,@fecha,@ingreso,@otros,@totalIngresos,@vivienda,@educacion,@salud,@vestimenta,@alimentacion,@turismo,@totalGastos,@especial,@cargas,@parametro,@canasta,@porcentaje,@categoria,@factor,@factor,@limite,@base,@rebaja); SELECT CONVERT(int,SCOPE_IDENTITY());";
                        using (var cmd = Comando(sql, cn, tx))
                        {
                            Parametro(cmd, "@caso", SqlDbType.Int, casoId);
                            if (t.Id > 0) Parametro(cmd, "@id", SqlDbType.Int, t.Id);
                            Parametro(cmd, "@tipo", SqlDbType.VarChar, t.TipoIdentificacion, 20);
                            Parametro(cmd, "@ident", SqlDbType.NVarChar, t.Identificacion, 30);
                            Parametro(cmd, "@nombres", SqlDbType.NVarChar, t.Nombres, 120);
                            Parametro(cmd, "@apellidos", SqlDbType.NVarChar, t.Apellidos, 120);
                            Parametro(cmd, "@ciudad", SqlDbType.NVarChar, t.Ciudad.Length == 0 ? null : t.Ciudad, 120);
                            Parametro(cmd, "@fecha", SqlDbType.Date, t.FechaEntrega);
                            Dinero(cmd, "@ingreso", t.IngresoEsteEmpleador); Dinero(cmd, "@otros", t.IngresoOtrosEmpleadores);
                            Dinero(cmd, "@totalIngresos", resultado == null ? null : (decimal?)resultado.TotalIngresos);
                            Dinero(cmd, "@vivienda", t.GastoVivienda); Dinero(cmd, "@educacion", t.GastoEducacionArteCultura);
                            Dinero(cmd, "@salud", t.GastoSalud); Dinero(cmd, "@vestimenta", t.GastoVestimenta);
                            Dinero(cmd, "@alimentacion", t.GastoAlimentacion); Dinero(cmd, "@turismo", t.GastoTurismo);
                            Dinero(cmd, "@totalGastos", resultado == null ? null : (decimal?)resultado.TotalGastos);
                            Parametro(cmd, "@especial", SqlDbType.Bit, t.CondicionEspecial);
                            Parametro(cmd, "@cargas", SqlDbType.Int, t.NumeroCargas);
                            Parametro(cmd, "@parametro", SqlDbType.Int, parametro == null ? null : (object)parametro.Id);
                            Dinero(cmd, "@canasta", parametro == null ? null : (decimal?)parametro.CanastaEnero);
                            var porcentaje = cmd.Parameters.Add("@porcentaje", SqlDbType.Decimal);
                            porcentaje.Precision = 9; porcentaje.Scale = 6;
                            porcentaje.Value = parametro == null ? (object)DBNull.Value : parametro.PorcentajeRebaja;
                            Parametro(cmd, "@categoria", SqlDbType.VarChar,
                                resultado == null ? null : (t.CondicionEspecial == true ? "CONDICION_ESPECIAL" : "CARGAS"), 20);
                            Parametro(cmd, "@factor", SqlDbType.Int, resultado == null ? null : (object)resultado.NumeroCanastas);
                            Dinero(cmd, "@limite", resultado == null ? null : (decimal?)resultado.LimiteGastos);
                            Dinero(cmd, "@base", resultado == null ? null : (decimal?)resultado.BaseRebaja);
                            Dinero(cmd, "@rebaja", resultado == null ? null : (decimal?)resultado.Rebaja);
                            if (t.Id > 0)
                            {
                                if (cmd.ExecuteNonQuery() != 1) throw new InvalidOperationException("El trabajador no pertenece a este caso.");
                            }
                            else t.Id = Convert.ToInt32(cmd.ExecuteScalar(), CultureInfo.InvariantCulture);
                        }
                        Cliente360ActividadService.RegistrarVenta(tx.Connection, tx, casoId, usuarioId, "Proyección de gastos guardada"); tx.Commit();
                        return t.Id;
                    }
                    catch (SqlException ex) when (ex.Number == 2601 || ex.Number == 2627)
                    {
                        tx.Rollback();
                        throw new InvalidOperationException("Ya existe un trabajador con ese tipo y número de identificación en este caso.", ex);
                    }
                    catch { tx.Rollback(); throw; }
                }
            }
        }

        private static void Dinero(SqlCommand cmd, string nombre, decimal? valor)
        {
            var p = cmd.Parameters.Add(nombre, SqlDbType.Decimal);
            p.Precision = 19; p.Scale = 2;
            p.Value = valor.HasValue ? (object)valor.Value : DBNull.Value;
        }

        public static void EliminarTrabajador(int casoId, int trabajadorId, int usuarioId, int perfil)
        {
            using (var cn = Conexion())
            {
                cn.Open();
                using (var tx = cn.BeginTransaction())
                {
                    try
                    {
                        var caso = ObtenerCaso(casoId, cn, tx, true);
                        ValidarAcceso(caso, usuarioId, perfil, true);
                        using (var cmd = Comando("DELETE FROM dbo.GTPROYECCIONGASTOSTRABAJADOR WHERE Id=@id AND IdClienteServicio=@caso", cn, tx))
                        {
                            Parametro(cmd, "@id", SqlDbType.Int, trabajadorId);
                            Parametro(cmd, "@caso", SqlDbType.Int, casoId);
                            if (cmd.ExecuteNonQuery() != 1)
                                throw new InvalidOperationException("El trabajador no pertenece a este caso.");
                        }
                        Cliente360ActividadService.RegistrarVenta(tx.Connection, tx, casoId, usuarioId, "Trabajador de proyección eliminado"); tx.Commit();
                    }
                    catch { tx.Rollback(); throw; }
                }
            }
        }

        public static List<string> ValidarFinalizacion(int casoId, int usuarioId, int perfil)
        {
            var errores = new List<string>();
            using (var cn = Conexion())
            {
                cn.Open();
                var caso = ObtenerCaso(casoId, cn);
                ValidarAcceso(caso, usuarioId, perfil, true);
                if (!caso.AnioFiscal.HasValue)
                {
                    errores.Add("Año fiscal no registrado en la gestión. No es posible calcular la Proyección de Gastos hasta definir el ejercicio fiscal.");
                    return errores;
                }
                var parametros = ObtenerParametros(caso.AnioFiscal.Value, cn);
                if (parametros == null)
                {
                    errores.Add("No existe configuración vigente para Proyección de Gastos del ejercicio fiscal " + caso.AnioFiscal + ".");
                    return errores;
                }
                var cabecera = ObtenerCabecera(casoId);
                if (cabecera == null || cabecera.AnioFiscal != caso.AnioFiscal.Value || string.IsNullOrWhiteSpace(cabecera.NombreEmpleador) ||
                    string.IsNullOrWhiteSpace(cabecera.RucEmpleador) || cabecera.RucEmpleador.Length != 13)
                    errores.Add("Complete el nombre y RUC del empleador de este ejercicio.");
                var lista = Listar(casoId, cn);
                if (lista.Count == 0) errores.Add("Agregue al menos un trabajador.");
                foreach (var t in lista)
                {
                    string nombre = (t.Apellidos + " " + t.Nombres).Trim();
                    if (string.IsNullOrWhiteSpace(t.Ciudad) || !t.FechaEntrega.HasValue)
                        errores.Add(nombre + ": complete ciudad y fecha de entrega.");
                    try
                    {
                        if (t.TipoIdentificacion == "C" && !RdepStore.ValidarCedula(t.Identificacion))
                            throw new InvalidOperationException("La cédula no es válida.");
                        if (t.TipoIdentificacion == "R" && (t.Identificacion.Length != 13 || t.Identificacion.Any(c => !char.IsDigit(c))))
                            throw new InvalidOperationException("El RUC del trabajador no es válido.");
                        var esperado = ProyeccionGastosMotor.Calcular(Entrada(t, caso.AnioFiscal.Value), parametros);
                        if (t.ParametroId != parametros.Id || t.TotalIngresos != esperado.TotalIngresos ||
                            t.TotalGastos != esperado.TotalGastos || t.NumeroCanastas != esperado.NumeroCanastas ||
                            t.FactorAplicado != esperado.NumeroCanastas ||
                            t.CategoriaFactor != (t.CondicionEspecial == true ? "CONDICION_ESPECIAL" : "CARGAS") ||
                            t.LimiteGastos != esperado.LimiteGastos || t.BaseRebaja != esperado.BaseRebaja ||
                            t.RebajaProyectada != esperado.Rebaja || t.CanastaAplicada != parametros.CanastaEnero ||
                            t.PorcentajeAplicado != parametros.PorcentajeRebaja)
                            errores.Add(nombre + ": guarde un cálculo actualizado con los parámetros del ejercicio.");
                    }
                    catch (InvalidOperationException ex) { errores.Add(nombre + ": " + ex.Message); }
                }
            }
            return errores;
        }

        private static List<Candidato> CandidatosRdep(int casoDestino, SqlConnection cn, SqlTransaction tx = null)
        {
            var lista = new List<Candidato>();
            using (var cmd = Comando(@"SELECT d.IdDetalle,d.IdClienteServicio,d.DatosJson
FROM dbo.GTCLIENTESSERVICIOS destino
JOIN dbo.GTCLIENTESSERVICIOS origen ON origen.idCliente=destino.idCliente
    AND TRY_CONVERT(int,LTRIM(RTRIM(origen.anio)))=TRY_CONVERT(int,LTRIM(RTRIM(destino.anio)))
JOIN dbo.GTRDEPDETALLE d ON d.IdClienteServicio=origen.sec
WHERE destino.sec=@caso AND destino.idServicio=97 AND destino.idCliente IS NOT NULL
AND TRY_CONVERT(int,LTRIM(RTRIM(destino.anio))) BETWEEN 2000 AND 2100
AND origen.idServicio=53 AND ISNULL(origen.estadoEliminado,'')<>'SI' AND ISNULL(origen.estado,'') NOT IN ('COTIZACION','ELIMINADO')
AND d.Estado='A' AND d.TipoRegistro='EMPLEADO' ORDER BY d.IdDetalle", cn, tx))
            {
                Parametro(cmd, "@caso", SqlDbType.Int, casoDestino);
                var serializador = new JavaScriptSerializer { MaxJsonLength = int.MaxValue, RecursionLimit = 64 };
                using (var r = cmd.ExecuteReader()) while (r.Read())
                {
                    try
                    {
                        var registro = serializador.Deserialize<RdepRegistro>(Convert.ToString(r["DatosJson"]));
                        var e = registro == null ? null : registro.empleado;
                        string tipo = TipoNormalizado(e == null ? null : e.tipIdRet);
                        if (tipo == null || e == null || string.IsNullOrWhiteSpace(e.idRet) || e.idRet.Trim().Length > 30 ||
                            string.IsNullOrWhiteSpace(e.nombreTrab) || e.nombreTrab.Trim().Length > 120 ||
                            string.IsNullOrWhiteSpace(e.apellidoTrab) || e.apellidoTrab.Trim().Length > 120) continue;
                        lista.Add(new Candidato { Id = Convert.ToInt32(r["IdDetalle"]), CasoOrigen = Convert.ToInt32(r["IdClienteServicio"]),
                            TipoIdentificacion = tipo, Identificacion = e.idRet.Trim().ToUpperInvariant(), Nombres = e.nombreTrab.Trim(),
                            Apellidos = e.apellidoTrab.Trim(), NumeroCargas = e.numCargRebGastPers >= 0 ? (int?)e.numCargRebGastPers : null,
                            IngresoEsteEmpleador = registro.ingGravConEsteEmpl, IngresoOtrosEmpleadores = registro.intGrabGen,
                            GastoVivienda = registro.deducVivienda, GastoSalud = registro.deducSalud,
                            GastoEducacionArteCultura = registro.deducEducartcult, GastoAlimentacion = registro.deducAliement,
                            GastoVestimenta = registro.deducVestim, GastoTurismo = registro.deduccionTurismo,
                            CondicionEspecial = e.enfcatastro == "SI" || e.tipoTrabajDiscap == "02" || e.tipoTrabajDiscap == "03" });
                    }
                    catch (Exception) { /* El registro JSON ajeno no se ofrece para importación. */ }
                }
            }
            var existentes = Listar(casoDestino, cn, tx);
            foreach (var c in lista)
            {
                var t = existentes.FirstOrDefault(x => Clave(x.TipoIdentificacion, x.Identificacion) == Clave(c.TipoIdentificacion, c.Identificacion));
                c.YaRegistrado = t != null;
                c.PuedeCompletar = t != null && t.OrigenIdentidad == "RDEP" && t.OrigenIdClienteServicio == c.CasoOrigen &&
                    !t.ParametroId.HasValue && (!t.IngresoEsteEmpleador.HasValue || !t.IngresoOtrosEmpleadores.HasValue ||
                    !t.GastoVivienda.HasValue || !t.GastoSalud.HasValue || !t.GastoEducacionArteCultura.HasValue ||
                    !t.GastoAlimentacion.HasValue || !t.GastoVestimenta.HasValue || !t.GastoTurismo.HasValue ||
                    !t.CondicionEspecial.HasValue);
                if (c.PuedeCompletar) c.IdTrabajadorDestino = t.Id;
            }
            return lista;
        }

        public static List<Candidato> CandidatosRdep(int casoDestino)
        {
            using (var cn = Conexion()) { cn.Open(); return CandidatosRdep(casoDestino, cn); }
        }

        public static int ImportarRdep(int casoDestino, int usuarioId, int perfil, IEnumerable<int> seleccionados, IEnumerable<int> usarCargas)
        {
            var ids = (seleccionados ?? Enumerable.Empty<int>()).Where(x => x > 0).Distinct().ToList();
            if (ids.Count == 0) return 0;
            var cargas = new HashSet<int>(usarCargas ?? Enumerable.Empty<int>());
            using (var cn = Conexion())
            {
                cn.Open();
                using (var tx = cn.BeginTransaction())
                {
                    try
                    {
                        var caso = ObtenerCaso(casoDestino, cn, tx, true);
                        ValidarAcceso(caso, usuarioId, perfil, true);
                        if (!caso.AnioFiscal.HasValue) throw new InvalidOperationException("La gestión no tiene año fiscal; no es posible importar desde RDEP.");
                        var disponibles = CandidatosRdep(casoDestino, cn, tx).ToDictionary(c => c.Id);
                        var seleccion = ids.Select(id => { Candidato c; if (!disponibles.TryGetValue(id, out c))
                            throw new InvalidOperationException("Un trabajador de RDEP ya no está disponible para este cliente y ejercicio."); return c; }).ToList();
                        if (seleccion.Any(c => c.YaRegistrado && !c.PuedeCompletar) || seleccion.GroupBy(c => Clave(c.TipoIdentificacion, c.Identificacion)).Any(g => g.Count() > 1))
                            throw new InvalidOperationException("El trabajador ya está registrado o se seleccionaron varios orígenes para la misma identidad.");
                        var cabecera = ObtenerCabecera(casoDestino);
                        if (cabecera == null)
                        {
                            string ruc = caso.IdentificacionCliente != null && caso.IdentificacionCliente.Length == 13 ? caso.IdentificacionCliente : null;
                            GuardarCabecera(casoDestino, caso.AnioFiscal.Value, ruc, caso.Cliente, cn, tx);
                        }
                        foreach (var c in seleccion)
                        {
                            string sql = c.PuedeCompletar
                                ? @"UPDATE dbo.GTPROYECCIONGASTOSTRABAJADOR SET
IngresoEsteEmpleador=COALESCE(IngresoEsteEmpleador,@ingreso),IngresoOtrosEmpleadores=COALESCE(IngresoOtrosEmpleadores,@otros),
GastoVivienda=COALESCE(GastoVivienda,@vivienda),GastoSalud=COALESCE(GastoSalud,@salud),
GastoEducacionArteCultura=COALESCE(GastoEducacionArteCultura,@educacion),GastoAlimentacion=COALESCE(GastoAlimentacion,@alimentacion),
GastoVestimenta=COALESCE(GastoVestimenta,@vestimenta),GastoTurismo=COALESCE(GastoTurismo,@turismo),
CondicionEspecial=COALESCE(CondicionEspecial,@especial),NumeroCargas=COALESCE(NumeroCargas,@cargas),
ActualizadoEn=SYSUTCDATETIME()
WHERE Id=@id AND IdClienteServicio=@caso AND OrigenIdentidad='RDEP' AND OrigenIdClienteServicio=@origen AND ParametroId IS NULL"
                                : @"INSERT dbo.GTPROYECCIONGASTOSTRABAJADOR
(IdClienteServicio,TipoIdentificacion,Identificacion,Nombres,Apellidos,NumeroCargas,OrigenIdentidad,OrigenIdClienteServicio,
IngresoEsteEmpleador,IngresoOtrosEmpleadores,GastoVivienda,GastoSalud,GastoEducacionArteCultura,GastoAlimentacion,
GastoVestimenta,GastoTurismo,CondicionEspecial)
VALUES(@caso,@tipo,@ident,@nombres,@apellidos,@cargas,'RDEP',@origen,
@ingreso,@otros,@vivienda,@salud,@educacion,@alimentacion,@vestimenta,@turismo,@especial)";
                            using (var cmd = Comando(sql, cn, tx))
                            {
                                Parametro(cmd, "@caso", SqlDbType.Int, casoDestino);
                                if (c.PuedeCompletar) Parametro(cmd, "@id", SqlDbType.Int, c.IdTrabajadorDestino);
                                else
                                {
                                    Parametro(cmd, "@tipo", SqlDbType.VarChar, c.TipoIdentificacion, 20);
                                    Parametro(cmd, "@ident", SqlDbType.NVarChar, c.Identificacion, 30);
                                    Parametro(cmd, "@nombres", SqlDbType.NVarChar, c.Nombres, 120);
                                    Parametro(cmd, "@apellidos", SqlDbType.NVarChar, c.Apellidos, 120);
                                }
                                Parametro(cmd, "@cargas", SqlDbType.Int, cargas.Contains(c.Id) ? (object)c.NumeroCargas : null);
                                Parametro(cmd, "@origen", SqlDbType.Int, c.CasoOrigen);
                                Dinero(cmd, "@ingreso", c.IngresoEsteEmpleador); Dinero(cmd, "@otros", c.IngresoOtrosEmpleadores);
                                Dinero(cmd, "@vivienda", c.GastoVivienda); Dinero(cmd, "@salud", c.GastoSalud);
                                Dinero(cmd, "@educacion", c.GastoEducacionArteCultura); Dinero(cmd, "@alimentacion", c.GastoAlimentacion);
                                Dinero(cmd, "@vestimenta", c.GastoVestimenta); Dinero(cmd, "@turismo", c.GastoTurismo);
                                Parametro(cmd, "@especial", SqlDbType.Bit, c.CondicionEspecial);
                                if (cmd.ExecuteNonQuery() != 1)
                                    throw new InvalidOperationException("No se pudo incorporar el trabajador al caso de Proyección.");
                            }
                        }
                        Cliente360ActividadService.RegistrarVenta(tx.Connection, tx, casoDestino, usuarioId, "RDEP importado a proyección de gastos"); tx.Commit(); return seleccion.Count;
                    }
                    catch (SqlException ex) when (ex.Number == 2601 || ex.Number == 2627)
                    {
                        tx.Rollback(); throw new InvalidOperationException("Uno de los trabajadores ya existe en este caso.", ex);
                    }
                    catch { tx.Rollback(); throw; }
                }
            }
        }

        public static List<Candidato> CandidatosProyeccion(int casoDestinoRdep)
        {
            using (var cn = Conexion())
            {
                cn.Open();
                var lista = new List<Candidato>();
                using (var cmd = Comando(@"SELECT p.Id,p.IdClienteServicio,p.TipoIdentificacion,p.Identificacion,p.Nombres,p.Apellidos,p.NumeroCargas,
p.GastoVivienda,p.GastoSalud,p.GastoEducacionArteCultura,p.GastoAlimentacion,p.GastoVestimenta,p.GastoTurismo
FROM dbo.GTCLIENTESSERVICIOS destino
JOIN dbo.GTCLIENTESSERVICIOS origen ON origen.idCliente=destino.idCliente
    AND TRY_CONVERT(int,LTRIM(RTRIM(origen.anio)))=TRY_CONVERT(int,LTRIM(RTRIM(destino.anio)))
JOIN dbo.GTPROYECCIONGASTOS h ON h.IdClienteServicio=origen.sec
JOIN dbo.GTPROYECCIONGASTOSTRABAJADOR p ON p.IdClienteServicio=h.IdClienteServicio
WHERE destino.sec=@caso AND destino.idServicio=53 AND destino.idCliente IS NOT NULL
AND TRY_CONVERT(int,LTRIM(RTRIM(destino.anio))) BETWEEN 2000 AND 2100
AND origen.idServicio=97 AND h.AnioFiscal=TRY_CONVERT(int,LTRIM(RTRIM(origen.anio)))
AND ISNULL(origen.estadoEliminado,'')<>'SI' AND ISNULL(origen.estado,'') NOT IN ('COTIZACION','ELIMINADO')
ORDER BY p.Id", cn))
                {
                    Parametro(cmd, "@caso", SqlDbType.Int, casoDestinoRdep);
                    using (var r = cmd.ExecuteReader()) while (r.Read())
                    {
                        lista.Add(new Candidato { Id = Convert.ToInt32(r["Id"]), CasoOrigen = Convert.ToInt32(r["IdClienteServicio"]),
                            TipoIdentificacion = Texto(r, "TipoIdentificacion"), Identificacion = Texto(r, "Identificacion"),
                            Nombres = Texto(r, "Nombres"), Apellidos = Texto(r, "Apellidos"), NumeroCargas = Entero(r, "NumeroCargas"),
                            GastoVivienda = DecimalNullable(r, "GastoVivienda"), GastoSalud = DecimalNullable(r, "GastoSalud"),
                            GastoEducacionArteCultura = DecimalNullable(r, "GastoEducacionArteCultura"),
                            GastoAlimentacion = DecimalNullable(r, "GastoAlimentacion"), GastoVestimenta = DecimalNullable(r, "GastoVestimenta"),
                            GastoTurismo = DecimalNullable(r, "GastoTurismo") });
                    }
                }
                return lista;
            }
        }
    }
}
