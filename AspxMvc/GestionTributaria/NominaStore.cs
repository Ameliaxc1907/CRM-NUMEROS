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
    // Solo DML sobre las tablas instaladas manualmente con CrearNomina.sql.
    public static class NominaStore
    {
        public sealed class Venta
        {
            public int Id { get; set; }
            public int ClienteId { get; set; }
            public int ServicioId { get; set; }
            public int Anio { get; set; }
            public int Mes { get; set; }
            public int? EstadoProceso { get; set; }
            public int? AsignacionUsuario { get; set; }
            public string EstadoVenta { get; set; }
            public string Cliente { get; set; }
            public string Identificacion { get; set; }
            public string Proceso { get; set; }
        }
        public sealed class MesVenta
        {
            public int Id { get; set; }
            public int Mes { get; set; }
            public int ServicioId { get; set; }
            public string Estado { get; set; }
        }
        public sealed class Empleado
        {
            public int Id { get; set; }
            public string TipoIdentificacion { get; set; }
            public string Identificacion { get; set; }
            public string Nombres { get; set; }
            public string Apellidos { get; set; }
            public string Estado { get; set; }
            public ConfiguracionDatos Configuracion { get; set; }
        }
        public sealed class IdentidadTrabajador
        {
            public int Id { get; set; }
            public string TipoIdentificacion { get; set; }
            public string Identificacion { get; set; }
            public string Nombres { get; set; }
            public string Apellidos { get; set; }
        }
        public sealed class ConfiguracionDatos
        {
            public int Id { get; set; }
            public DateTime Desde { get; set; }
            public DateTime FechaIngreso { get; set; }
            public DateTime? Hasta { get; set; }
            public DateTime? FechaSalida { get; set; }
            public string Departamento { get; set; }
            public string Cargo { get; set; }
            public string Regimen { get; set; }
            public string ModalidadD13 { get; set; }
            public string ModalidadD14 { get; set; }
            public string ModalidadFondo { get; set; }
            public string RegionD14 { get; set; }
            public string Observacion { get; set; }
            public decimal? SueldoReferencialCompleto { get; set; }
            public decimal? HorasJornadaDiaria { get; set; }
            public decimal SueldoAplicable { get; set; }
            public decimal HorasSemanales { get; set; }
            public bool AfiliadoIess { get; set; }
            public bool? OtroEmpleadorTiempoCompleto { get; set; }
            public decimal? BaseMinimaIessOcupacional { get; set; }
        }
        public sealed class NovedadDatos
        {
            public long Id { get; set; }
            public int EmpleadoId { get; set; }
            public string Concepto { get; set; }
            public string Naturaleza { get; set; }
            public string Detalle { get; set; }
            public string Referencia { get; set; }
            public decimal? Cantidad { get; set; }
            public decimal? Horas { get; set; }
            public decimal? Dias { get; set; }
            public decimal? Importe { get; set; }
            public decimal? DiasAusencia { get; set; }
            public decimal? DiasConfirmadosRemunerados { get; set; }
            public decimal? DiasCubiertosIess { get; set; }
            public decimal? ValorConfirmado { get; set; }
            public DateTime? FechaAplicacion { get; set; }
        }
        public sealed class RolEmpleado
        {
            public int EmpleadoId { get; set; }
            public string Nombres { get; set; }
            public string Apellidos { get; set; }
            public string Identificacion { get; set; }
            public string Cargo { get; set; }
            public string Departamento { get; set; }
            public DateTime? FechaIngreso { get; set; }
            public string Regimen { get; set; }
            public decimal Dias { get; set; }
            public decimal Ingresos { get; set; }
            public decimal Egresos { get; set; }
            public decimal Liquido { get; set; }
            public List<NominaMotor.Linea> Lineas { get; set; } = new List<NominaMotor.Linea>();
        }
        public sealed class EstadoPeriodo
        {
            public string Estado { get; set; } = "SIN GUARDAR";
            public int Revision { get; set; }
            public DateTime? CerradoEn { get; set; }
        }
        public sealed class ListaMensualFila
        {
            public int EmpleadoId { get; set; }
            public string Nombres { get; set; }
            public string Apellidos { get; set; }
            public string Identificacion { get; set; }
            public decimal? DiasComputables { get; set; }
            public decimal? DiasRemunerados { get; set; }
            public decimal? DiasAusencia { get; set; }
            public string Observacion { get; set; }
            public string Estado { get; set; }
            public string DiasTrabajadosStr { get { return (DiasRemunerados ?? DiasComputables ?? 30m).ToString("0.####", CultureInfo.InvariantCulture); } }
            public string NombreCompleto { get { return (Apellidos + " " + Nombres).Trim(); } }
        }
        public sealed class AjusteListaMensual
        {
            public int EmpleadoId { get; set; }
            public decimal DiasTrabajados { get; set; }
            public string Observacion { get; set; }
        }
        public sealed class FilaListaAnual
        {
            public int VentaId { get; set; }
            public int Mes { get; set; }
            public int EmpleadoId { get; set; }
            public string Trabajador { get; set; }
            public string Identificacion { get; set; }
            public decimal? DiasRemunerados { get; set; }
            public string Observacion { get; set; }
            public string Estado { get; set; }
        }
        public sealed class HoraIess
        {
            public int VentaId { get; set; }
            public int Mes { get; set; }
            public int EmpleadoId { get; set; }
            public string Trabajador { get; set; }
            public string Identificacion { get; set; }
            public string Concepto { get; set; }
            public decimal Importe { get; set; }
        }

        private static SqlConnection Abrir()
        {
            var c = new SqlConnection(ConfigurationManager.ConnectionStrings["DB_9AE444_facturacionAvConnectionString"].ConnectionString);
            c.Open();
            return c;
        }
        private static SqlCommand Comando(SqlConnection c, SqlTransaction tx, string sql)
        { var q = new SqlCommand(sql, c, tx); q.CommandTimeout = 30; return q; }
        private static void P(SqlCommand q, string nombre, object valor)
        { q.Parameters.AddWithValue(nombre, valor ?? DBNull.Value); }
        private static string S(SqlDataReader r, string campo)
        { int i = r.GetOrdinal(campo); return r.IsDBNull(i) ? "" : Convert.ToString(r.GetValue(i), CultureInfo.InvariantCulture); }
        private static int I(SqlDataReader r, string campo)
        { int i = r.GetOrdinal(campo); return r.IsDBNull(i) ? 0 : Convert.ToInt32(r.GetValue(i), CultureInfo.InvariantCulture); }
        private static int? IN(SqlDataReader r, string campo)
        { int i = r.GetOrdinal(campo); return r.IsDBNull(i) ? (int?)null : Convert.ToInt32(r.GetValue(i), CultureInfo.InvariantCulture); }
        private static decimal? D(SqlDataReader r, string campo)
        { int i = r.GetOrdinal(campo); return r.IsDBNull(i) ? (decimal?)null : Convert.ToDecimal(r.GetValue(i), CultureInfo.InvariantCulture); }
        private static DateTime? DT(SqlDataReader r, string campo)
        { int i = r.GetOrdinal(campo); return r.IsDBNull(i) ? (DateTime?)null : Convert.ToDateTime(r.GetValue(i), CultureInfo.InvariantCulture); }
        private static bool B(SqlDataReader r, string campo)
        { int i = r.GetOrdinal(campo); return !r.IsDBNull(i) && Convert.ToBoolean(r.GetValue(i), CultureInfo.InvariantCulture); }
        private static DateTime Max(DateTime a, DateTime b, DateTime c)
        { DateTime m = a > b ? a : b; return m > c ? m : c; }
        private static DateTime Min(DateTime a, DateTime b, DateTime c)
        { DateTime m = a < b ? a : b; return m < c ? m : c; }
        private static int NumeroPeriodo(string valor, bool anio)
        {
            int n;
            if (!int.TryParse((valor ?? "").Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out n) ||
                (anio ? n < 2000 || n > 2200 : n < 1 || n > 12))
                throw new InvalidOperationException("La venta no tiene un " + (anio ? "año" : "mes") + " válido para nómina.");
            return n;
        }

        public static Venta ObtenerVenta(int id)
        {
            using (var c = Abrir()) using (var q = Comando(c, null,
                "SELECT v.sec,v.idCliente,v.idServicio,v.anio,v.mes,v.estado,v.estadoProceso,v.asignacionUsuario,v.proceso," +
                " c.nombreRazonSocial,c.numeroIdentificacion FROM dbo.GTCLIENTESSERVICIOS v" +
                " JOIN dbo.CLIENTES c ON c.codCliente=v.idCliente WHERE v.sec=@id"))
            {
                P(q, "@id", id);
                using (var r = q.ExecuteReader())
                {
                    if (!r.Read()) throw new InvalidOperationException("No se encontró la venta de Nómina.");
                    int servicio = I(r, "idServicio");
                    if (servicio < 85 || servicio > 87) throw new InvalidOperationException("La venta no corresponde a Nómina Básico, Ideal o Premium.");
                    return new Venta { Id = id, ClienteId = I(r, "idCliente"), ServicioId = servicio,
                        Anio = NumeroPeriodo(S(r, "anio"), true), Mes = NumeroPeriodo(S(r, "mes"), false),
                        EstadoVenta = S(r, "estado"), EstadoProceso = IN(r, "estadoProceso"),
                        AsignacionUsuario = IN(r, "asignacionUsuario"), Proceso = S(r, "proceso"),
                        Cliente = S(r, "nombreRazonSocial"), Identificacion = S(r, "numeroIdentificacion") };
                }
            }
        }

        public static List<MesVenta> ObtenerAnual(int cliente, int anio)
        {
            var resultado = new List<MesVenta>();
            using (var c = Abrir()) using (var q = Comando(c, null,
                "SELECT v.sec,v.idServicio,v.anio,v.mes,v.estado AS EstadoVenta,p.Estado AS EstadoNomina" +
                " FROM dbo.GTCLIENTESSERVICIOS v LEFT JOIN dbo.NominaPeriodo p ON p.IdClienteServicio=v.sec" +
                " WHERE v.idCliente=@cliente AND v.idServicio IN (85,86,87) AND v.anio=@anio" +
                " AND ISNULL(v.estado,'') NOT IN ('COTIZACION','ELIMINADO') ORDER BY v.sec"))
            {
                P(q, "@cliente", cliente); P(q, "@anio", anio.ToString(CultureInfo.InvariantCulture));
                using (var r = q.ExecuteReader()) while (r.Read())
                {
                    int mes;
                    if (!int.TryParse(S(r, "mes"), out mes) || mes < 1 || mes > 12) continue;
                    string estado = S(r, "EstadoNomina");
                    resultado.Add(new MesVenta { Id = I(r, "sec"), Mes = mes, ServicioId = I(r, "idServicio"),
                        Estado = estado.Length == 0 ? "SIN GUARDAR" : estado });
                }
            }
            return resultado;
        }

        public static List<KeyValuePair<int, int>> ObtenerAniosCliente(int cliente)
        {
            var anios = new Dictionary<int, int>();
            using (var c = Abrir()) using (var q = Comando(c, null,
                "SELECT v.sec,v.anio FROM dbo.GTCLIENTESSERVICIOS v WHERE v.idCliente=@c" +
                " AND v.idServicio IN (85,86,87) AND ISNULL(v.estado,'') NOT IN ('COTIZACION','ELIMINADO') ORDER BY v.sec"))
            {
                P(q, "@c", cliente);
                using (var r = q.ExecuteReader()) while (r.Read())
                {
                    int anio;
                    if (int.TryParse(S(r, "anio"), out anio) && anio >= 2000 && anio <= 2200 && !anios.ContainsKey(anio))
                        anios.Add(anio, I(r, "sec"));
                }
            }
            return anios.OrderBy(x => x.Key).ToList();
        }

        public static EstadoPeriodo ObtenerEstado(int venta)
        {
            using (var c = Abrir()) using (var q = Comando(c, null,
                "SELECT Estado,Revision,CerradoEn FROM dbo.NominaPeriodo WHERE IdClienteServicio=@id"))
            {
                P(q, "@id", venta);
                using (var r = q.ExecuteReader())
                    return r.Read() ? new EstadoPeriodo { Estado = S(r, "Estado"), Revision = I(r, "Revision"),
                        CerradoEn = DT(r, "CerradoEn") } : new EstadoPeriodo();
            }
        }

        private static ConfiguracionDatos LeerConfiguracion(SqlDataReader r)
        {
            if (IN(r, "ConfigId") == null) return null;
            return new ConfiguracionDatos { Id = I(r, "ConfigId"), Desde = DT(r, "Desde").Value,
                Hasta = DT(r, "Hasta"), FechaIngreso = DT(r, "FechaIngreso").Value, FechaSalida = DT(r, "FechaSalida"),
                Departamento = S(r, "Departamento"), Cargo = S(r, "Cargo"), Regimen = S(r, "Regimen"),
                SueldoReferencialCompleto = D(r, "SueldoReferencialCompleto"), SueldoAplicable = D(r, "SueldoAplicable") ?? 0m,
                HorasSemanales = D(r, "HorasSemanales") ?? 0m, HorasJornadaDiaria = D(r, "HorasJornadaDiaria"),
                AfiliadoIess = B(r, "AfiliadoIess"),
                OtroEmpleadorTiempoCompleto = IN(r, "OtroEmpleadorTiempoCompleto").HasValue ? B(r, "OtroEmpleadorTiempoCompleto") : (bool?)null,
                BaseMinimaIessOcupacional = D(r, "BaseMinimaIessOcupacional"),
                ModalidadD13 = S(r, "ModalidadD13"), ModalidadD14 = S(r, "ModalidadD14"),
                ModalidadFondo = S(r, "ModalidadFondo"), RegionD14 = S(r, "RegionD14"), Observacion = S(r, "Observacion") };
        }

        // Solo identidad: la venta abierta habilita la fuente, pero los trabajadores son del cliente.
        public static List<IdentidadTrabajador> ObtenerTrabajadoresParaCompartir(int cliente)
        {
            var lista = new List<IdentidadTrabajador>();
            if (cliente <= 0) return lista;
            using (var c = Abrir()) using (var q = Comando(c, null,
                "SELECT e.Id,e.TipoIdentificacion,e.Identificacion,e.Nombres,e.Apellidos FROM dbo.NominaEmpleado e" +
                " WHERE e.ClienteId=@cliente AND e.Estado='ACTIVO' AND NULLIF(LTRIM(RTRIM(e.Identificacion)),'') IS NOT NULL" +
                " AND EXISTS (SELECT 1 FROM dbo.GTCLIENTESSERVICIOS v" +
                " LEFT JOIN dbo.NominaPeriodo p ON p.IdClienteServicio=v.sec" +
                " WHERE v.idCliente=e.ClienteId AND v.idServicio IN (85,86,87) AND v.estadoProceso IN (2,6)" +
                " AND ISNULL(v.estado,'') NOT IN ('COTIZACION','ELIMINADO')" +
                " AND ISNULL(v.estadoEliminado,'NO') <> 'SI' AND ISNULL(p.Estado,'BORRADOR') <> 'CERRADO')" +
                " ORDER BY e.Apellidos,e.Nombres,e.Id"))
            {
                P(q, "@cliente", cliente);
                using (var r = q.ExecuteReader()) while (r.Read())
                    lista.Add(new IdentidadTrabajador { Id = I(r, "Id"), TipoIdentificacion = S(r, "TipoIdentificacion"),
                        Identificacion = S(r, "Identificacion").Trim(), Nombres = S(r, "Nombres").Trim(),
                        Apellidos = S(r, "Apellidos").Trim() });
            }
            return lista.GroupBy(x => (x.TipoIdentificacion ?? "").Trim().ToUpperInvariant() + "|" +
                (x.Identificacion ?? "").Trim().ToUpperInvariant()).Select(x => x.First()).ToList();
        }

        public static List<Empleado> ObtenerEmpleados(int cliente, int anio, int mes)
        {
            DateTime inicio = new DateTime(anio, mes, 1), fin = inicio.AddMonths(1);
            var lista = new List<Empleado>();
            using (var c = Abrir()) using (var q = Comando(c, null,
                "SELECT e.Id,e.TipoIdentificacion,e.Identificacion,e.Nombres,e.Apellidos,e.Estado," +
                " x.Id AS ConfigId,x.Desde,x.Hasta,x.FechaIngreso,x.FechaSalida,x.Departamento,x.Cargo,x.Regimen," +
                " x.SueldoReferencialCompleto,x.SueldoAplicable,x.HorasSemanales,x.HorasJornadaDiaria,x.AfiliadoIess," +
                " x.ModalidadD13,x.ModalidadD14,x.ModalidadFondo,x.RegionD14,x.Observacion," +
                " x.OtroEmpleadorTiempoCompleto,x.BaseMinimaIessOcupacional" +
                " FROM dbo.NominaEmpleado e OUTER APPLY (SELECT TOP (1) * FROM dbo.NominaConfiguracionEmpleado z" +
                " WHERE z.EmpleadoId=e.Id AND z.Desde<@fin AND (z.Hasta IS NULL OR z.Hasta>@inicio) ORDER BY z.Desde DESC) x" +
                " WHERE e.ClienteId=@cliente ORDER BY e.Apellidos,e.Nombres,e.Id"))
            {
                P(q, "@cliente", cliente); P(q, "@inicio", inicio); P(q, "@fin", fin);
                using (var r = q.ExecuteReader()) while (r.Read())
                    lista.Add(new Empleado { Id = I(r, "Id"), TipoIdentificacion = S(r, "TipoIdentificacion"),
                        Identificacion = S(r, "Identificacion"), Nombres = S(r, "Nombres"), Apellidos = S(r, "Apellidos"),
                        Estado = S(r, "Estado"), Configuracion = LeerConfiguracion(r) });
            }
            return lista;
        }

        private static void VerificarEditable(SqlConnection c, SqlTransaction tx, Venta v)
        {
            using (var q = Comando(c, tx, "SELECT Estado FROM dbo.NominaPeriodo WITH (UPDLOCK,HOLDLOCK) WHERE IdClienteServicio=@id"))
            {
                P(q, "@id", v.Id); object estado = q.ExecuteScalar();
                if (estado != null && estado != DBNull.Value && Convert.ToString(estado) == "CERRADO")
                    throw new InvalidOperationException("El período está cerrado y su histórico es de solo lectura.");
            }
        }
        private static void AsegurarPeriodo(SqlConnection c, SqlTransaction tx, Venta v)
        {
            VerificarEditable(c, tx, v);
            using (var q = Comando(c, tx,
                "IF NOT EXISTS (SELECT 1 FROM dbo.NominaPeriodo WITH (UPDLOCK,HOLDLOCK) WHERE IdClienteServicio=@id)" +
                " INSERT dbo.NominaPeriodo(IdClienteServicio,ClienteId,ServicioId,Anio,Mes) VALUES(@id,@cliente,@servicio,@anio,@mes)"))
            {
                P(q, "@id", v.Id); P(q, "@cliente", v.ClienteId); P(q, "@servicio", v.ServicioId);
                P(q, "@anio", v.Anio); P(q, "@mes", v.Mes); q.ExecuteNonQuery();
            }
        }
        private static void Evento(SqlConnection c, SqlTransaction tx, int venta, int usuario, string accion, int revision, string detalle)
        {
            using (var q = Comando(c, tx,
                "INSERT dbo.NominaEvento(IdClienteServicio,Accion,UsuarioId,Revision,Detalle) VALUES(@v,@a,@u,@r,@d)"))
            { P(q, "@v", venta); P(q, "@a", accion); P(q, "@u", usuario > 0 ? (object)usuario : DBNull.Value);
                P(q, "@r", revision); P(q, "@d", detalle); q.ExecuteNonQuery(); }
        }
        private static int Revision(SqlConnection c, SqlTransaction tx, int venta)
        {
            using (var q = Comando(c, tx, "SELECT Revision FROM dbo.NominaPeriodo WHERE IdClienteServicio=@id"))
            { P(q, "@id", venta); return Convert.ToInt32(q.ExecuteScalar(), CultureInfo.InvariantCulture); }
        }
        private static void Invalidar(SqlConnection c, SqlTransaction tx, int venta)
        {
            using (var q = Comando(c, tx,
                "DELETE r FROM dbo.NominaResultadoConcepto r JOIN dbo.NominaPeriodoEmpleado pe ON pe.Id=r.PeriodoEmpleadoId" +
                " WHERE pe.IdClienteServicio=@id; UPDATE dbo.NominaPeriodo SET Estado='BORRADOR',Revision=Revision+1," +
                " VersionMotor=NULL,ActualizadoEn=SYSUTCDATETIME() WHERE IdClienteServicio=@id"))
            { P(q, "@id", venta); q.ExecuteNonQuery(); }
        }

        public static void GuardarBorrador(Venta v, int usuario)
        {
            using (var c = Abrir()) using (var tx = c.BeginTransaction(IsolationLevel.Serializable))
            {
                AsegurarPeriodo(c, tx, v);
                Evento(c, tx, v.Id, usuario, "GUARDADO", Revision(c, tx, v.Id), "Borrador de nómina guardado.");
                Cliente360ActividadService.RegistrarVenta(tx.Connection, tx, v.Id, usuario, "Borrador de nómina guardado"); tx.Commit();
            }
        }

        public static int GuardarEmpleado(Venta v, int usuario, Empleado e, ConfiguracionDatos config)
        {
            if (e == null || config == null || string.IsNullOrWhiteSpace(e.TipoIdentificacion) ||
                string.IsNullOrWhiteSpace(e.Nombres) || string.IsNullOrWhiteSpace(e.Apellidos))
                throw new InvalidOperationException("Complete la identidad y la configuración del trabajador.");
            if (config.Desde < config.FechaIngreso || config.SueldoAplicable <= 0 || config.HorasSemanales <= 0 || config.HorasSemanales > 40)
                throw new InvalidOperationException("Revise las fechas, el sueldo y la jornada.");
            if (config.Hasta.HasValue && config.Hasta <= config.Desde)
                throw new InvalidOperationException("El fin de vigencia debe ser posterior al inicio.");
            using (var c = Abrir()) using (var tx = c.BeginTransaction(IsolationLevel.Serializable))
            {
                AsegurarPeriodo(c, tx, v);
                int empleadoId = e.Id;
                if (empleadoId == 0)
                {
                    using (var q = Comando(c, tx,
                        "INSERT dbo.NominaEmpleado(ClienteId,TipoIdentificacion,Identificacion,Nombres,Apellidos)" +
                        " VALUES(@c,@t,@i,@n,@a); SELECT CAST(SCOPE_IDENTITY() AS int)"))
                    { P(q, "@c", v.ClienteId); P(q, "@t", e.TipoIdentificacion.Trim()); P(q, "@i", DbTexto(e.Identificacion));
                        P(q, "@n", e.Nombres.Trim()); P(q, "@a", e.Apellidos.Trim()); empleadoId = (int)q.ExecuteScalar(); }
                }
                else
                {
                    using (var q = Comando(c, tx,
                        "SELECT MAX(DATEADD(month,1,DATEFROMPARTS(p.Anio,p.Mes,1)))" +
                        " FROM dbo.NominaPeriodo p JOIN dbo.NominaPeriodoEmpleado pe ON pe.IdClienteServicio=p.IdClienteServicio" +
                        " WHERE pe.EmpleadoId=@e AND p.Estado='CERRADO'"))
                    { P(q, "@e", empleadoId); object limite = q.ExecuteScalar();
                        if (limite != null && limite != DBNull.Value && config.Desde < (DateTime)limite)
                            throw new InvalidOperationException("La vigencia nueva no puede alterar meses ya cerrados de este trabajador."); }
                    using (var q = Comando(c, tx,
                        "UPDATE dbo.NominaEmpleado SET TipoIdentificacion=@t,Identificacion=@i,Nombres=@n,Apellidos=@a" +
                        " WHERE Id=@id AND ClienteId=@c; SELECT @@ROWCOUNT"))
                    { P(q, "@id", empleadoId); P(q, "@c", v.ClienteId); P(q, "@t", e.TipoIdentificacion.Trim());
                        P(q, "@i", DbTexto(e.Identificacion)); P(q, "@n", e.Nombres.Trim()); P(q, "@a", e.Apellidos.Trim());
                        if ((int)q.ExecuteScalar() != 1) throw new InvalidOperationException("El trabajador no pertenece al cliente."); }
                }
                // [Desde,Hasta): se cierra la vigencia abierta anterior sin alterar sus valores históricos.
                using (var q = Comando(c, tx,
                    "UPDATE dbo.NominaConfiguracionEmpleado SET Hasta=@desde WHERE EmpleadoId=@e AND Hasta IS NULL AND Desde<@desde"))
                { P(q, "@e", empleadoId); P(q, "@desde", config.Desde); q.ExecuteNonQuery(); }
                using (var q = Comando(c, tx,
                    "SELECT COUNT(*) FROM dbo.NominaConfiguracionEmpleado WITH (UPDLOCK,HOLDLOCK)" +
                    " WHERE EmpleadoId=@e AND Desde<COALESCE(@hasta,CONVERT(date,'99991231',112))" +
                    " AND (Hasta IS NULL OR Hasta>@desde)"))
                { P(q, "@e", empleadoId); P(q, "@desde", config.Desde); P(q, "@hasta", (object)config.Hasta ?? DBNull.Value);
                    if ((int)q.ExecuteScalar() != 0) throw new InvalidOperationException("La nueva vigencia se solapa con otra configuración."); }
                using (var q = Comando(c, tx,
                    "INSERT dbo.NominaConfiguracionEmpleado(EmpleadoId,Desde,Hasta,FechaIngreso,FechaSalida,Departamento,Cargo,Regimen," +
                    "SueldoReferencialCompleto,SueldoAplicable,HorasSemanales,HorasJornadaDiaria,AfiliadoIess,ModalidadD13,ModalidadD14," +
                    "ModalidadFondo,RegionD14,Observacion,OtroEmpleadorTiempoCompleto,BaseMinimaIessOcupacional)" +
                    " VALUES(@e,@desde,@hasta,@ingreso,@salida,@depto,@cargo,'PRIVADO_CT'," +
                    "@referencial,@sueldo,@horas,@diarias,@iess,@d13,@d14,@fondo,@region,@obs,@otro,@baseMin)"))
                {
                    P(q, "@e", empleadoId); P(q, "@desde", config.Desde); P(q, "@hasta", (object)config.Hasta ?? DBNull.Value);
                    P(q, "@ingreso", config.FechaIngreso); P(q, "@salida", (object)config.FechaSalida ?? DBNull.Value);
                    P(q, "@depto", DbTexto(config.Departamento)); P(q, "@cargo", DbTexto(config.Cargo));
                    P(q, "@referencial", (object)config.SueldoReferencialCompleto ?? DBNull.Value);
                    P(q, "@sueldo", config.SueldoAplicable); P(q, "@horas", config.HorasSemanales);
                    P(q, "@diarias", (object)config.HorasJornadaDiaria ?? DBNull.Value); P(q, "@iess", config.AfiliadoIess);
                    P(q, "@d13", config.ModalidadD13); P(q, "@d14", config.ModalidadD14);
                    P(q, "@fondo", config.ModalidadFondo); P(q, "@region", config.RegionD14); P(q, "@obs", DbTexto(config.Observacion));
                    P(q, "@otro", (object)config.OtroEmpleadorTiempoCompleto ?? DBNull.Value);
                    P(q, "@baseMin", (object)config.BaseMinimaIessOcupacional ?? DBNull.Value);
                    q.ExecuteNonQuery();
                }
                Invalidar(c, tx, v.Id);
                // La configuración es compartida por las ventas mensuales del cliente.
                // Otros meses abiertos afectados dejan de mostrar cálculos anteriores.
                using (var q = Comando(c, tx,
                    "DELETE r FROM dbo.NominaResultadoConcepto r JOIN dbo.NominaPeriodoEmpleado pe ON pe.Id=r.PeriodoEmpleadoId" +
                    " JOIN dbo.NominaPeriodo p ON p.IdClienteServicio=pe.IdClienteServicio" +
                    " WHERE pe.EmpleadoId=@e AND p.ClienteId=@c AND p.Estado<>'CERRADO' AND p.IdClienteServicio<>@v" +
                    " AND DATEFROMPARTS(p.Anio,p.Mes,1)<COALESCE(@hasta,CONVERT(date,'99991231',112))" +
                    " AND DATEADD(month,1,DATEFROMPARTS(p.Anio,p.Mes,1))>@desde;" +
                    " UPDATE p SET Estado='BORRADOR',Revision=Revision+1,VersionMotor=NULL,ActualizadoEn=SYSUTCDATETIME()" +
                    " FROM dbo.NominaPeriodo p WHERE p.ClienteId=@c AND p.Estado='CALCULADO' AND p.IdClienteServicio<>@v" +
                    " AND DATEFROMPARTS(p.Anio,p.Mes,1)<COALESCE(@hasta,CONVERT(date,'99991231',112))" +
                    " AND DATEADD(month,1,DATEFROMPARTS(p.Anio,p.Mes,1))>@desde"))
                { P(q, "@e", empleadoId); P(q, "@c", v.ClienteId); P(q, "@v", v.Id);
                    P(q, "@desde", config.Desde); P(q, "@hasta", (object)config.Hasta ?? DBNull.Value); q.ExecuteNonQuery(); }
                Evento(c, tx, v.Id, usuario, "GUARDADO", Revision(c, tx, v.Id), "Configuración de trabajador guardada.");
                Cliente360ActividadService.RegistrarVenta(tx.Connection, tx, v.Id, usuario, "Empleado de nómina guardado"); tx.Commit(); return empleadoId;
            }
        }

        private static object DbTexto(string value) { return string.IsNullOrWhiteSpace(value) ? (object)DBNull.Value : value.Trim(); }

        private static int PeriodoEmpleadoId(SqlConnection c, SqlTransaction tx, Venta v, int empleado, bool crear)
        {
            using (var q = Comando(c, tx,
                "SELECT pe.Id FROM dbo.NominaPeriodoEmpleado pe JOIN dbo.NominaEmpleado e ON e.Id=pe.EmpleadoId" +
                " WHERE pe.IdClienteServicio=@v AND pe.EmpleadoId=@e AND e.ClienteId=@c"))
            { P(q, "@v", v.Id); P(q, "@e", empleado); P(q, "@c", v.ClienteId);
                object id = q.ExecuteScalar(); if (id != null) return (int)id; }
            if (!crear) return 0;
            using (var q = Comando(c, tx,
                "INSERT dbo.NominaPeriodoEmpleado(IdClienteServicio,EmpleadoId)" +
                " SELECT @v,e.Id FROM dbo.NominaEmpleado e WHERE e.Id=@e AND e.ClienteId=@c" +
                " AND EXISTS(SELECT 1 FROM dbo.NominaConfiguracionEmpleado x WHERE x.EmpleadoId=e.Id" +
                " AND x.Desde<@fin AND (x.Hasta IS NULL OR x.Hasta>@inicio)); SELECT CAST(SCOPE_IDENTITY() AS int)"))
            { P(q, "@v", v.Id); P(q, "@e", empleado); P(q, "@c", v.ClienteId);
                P(q, "@inicio", new DateTime(v.Anio, v.Mes, 1)); P(q, "@fin", new DateTime(v.Anio, v.Mes, 1).AddMonths(1));
                object id = q.ExecuteScalar();
                if (id == null || id == DBNull.Value) throw new InvalidOperationException("El trabajador no tiene configuración vigente en esta venta.");
                return (int)id; }
        }

        public static List<NovedadDatos> ObtenerNovedades(int venta, int empleado)
        {
            var lista = new List<NovedadDatos>();
            using (var c = Abrir()) using (var q = Comando(c, null,
                "SELECT n.Id,n.Concepto,n.Naturaleza,n.Cantidad,n.Horas,n.Dias,n.Importe,n.DiasAusencia," +
                "n.DiasConfirmadosRemunerados,n.DiasCubiertosIess,n.ValorConfirmado,n.Detalle,n.Referencia,n.FechaAplicacion" +
                " FROM dbo.NominaNovedad n JOIN dbo.NominaPeriodoEmpleado pe ON pe.Id=n.PeriodoEmpleadoId" +
                " WHERE pe.IdClienteServicio=@v AND pe.EmpleadoId=@e ORDER BY n.Id"))
            { P(q, "@v", venta); P(q, "@e", empleado);
                using (var r = q.ExecuteReader()) while (r.Read()) lista.Add(new NovedadDatos {
                    Id = Convert.ToInt64(r["Id"], CultureInfo.InvariantCulture), EmpleadoId = empleado,
                    Concepto = S(r, "Concepto"), Naturaleza = S(r, "Naturaleza"), Cantidad = D(r, "Cantidad"),
                    Horas = D(r, "Horas"), Dias = D(r, "Dias"), Importe = D(r, "Importe"),
                    DiasAusencia = D(r, "DiasAusencia"), DiasConfirmadosRemunerados = D(r, "DiasConfirmadosRemunerados"),
                    DiasCubiertosIess = D(r, "DiasCubiertosIess"), ValorConfirmado = D(r, "ValorConfirmado"),
                    Detalle = S(r, "Detalle"), Referencia = S(r, "Referencia"), FechaAplicacion = DT(r, "FechaAplicacion") }); }
            return lista;
        }

        // La cuadrícula operativa comparte NominaNovedad entre todos los trabajadores de la venta.
        public static List<NovedadDatos> ObtenerNovedadesVenta(int venta)
        {
            var lista = new List<NovedadDatos>();
            using (var c = Abrir()) using (var q = Comando(c, null,
                "SELECT n.Id,pe.EmpleadoId,n.Concepto,n.Naturaleza,n.Cantidad,n.Horas,n.Dias,n.Importe," +
                "n.DiasAusencia,n.DiasConfirmadosRemunerados,n.DiasCubiertosIess,n.ValorConfirmado," +
                "n.Detalle,n.Referencia,n.FechaAplicacion FROM dbo.NominaNovedad n" +
                " JOIN dbo.NominaPeriodoEmpleado pe ON pe.Id=n.PeriodoEmpleadoId" +
                " WHERE pe.IdClienteServicio=@v ORDER BY pe.EmpleadoId,n.Id"))
            {
                P(q, "@v", venta);
                using (var r = q.ExecuteReader()) while (r.Read()) lista.Add(new NovedadDatos {
                    Id = Convert.ToInt64(r["Id"], CultureInfo.InvariantCulture), EmpleadoId = I(r, "EmpleadoId"),
                    Concepto = S(r, "Concepto"), Naturaleza = S(r, "Naturaleza"), Cantidad = D(r, "Cantidad"),
                    Horas = D(r, "Horas"), Dias = D(r, "Dias"), Importe = D(r, "Importe"),
                    DiasAusencia = D(r, "DiasAusencia"), DiasConfirmadosRemunerados = D(r, "DiasConfirmadosRemunerados"),
                    DiasCubiertosIess = D(r, "DiasCubiertosIess"), ValorConfirmado = D(r, "ValorConfirmado"),
                    Detalle = S(r, "Detalle"), Referencia = S(r, "Referencia"), FechaAplicacion = DT(r, "FechaAplicacion") });
            }
            return lista;
        }

        public static List<ListaMensualFila> ObtenerListaMensual(Venta v, bool calculado)
        {
            var lista = new List<ListaMensualFila>();
            DateTime inicio = new DateTime(v.Anio, v.Mes, 1);
            using (var c = Abrir())
            {
                var ids = TrabajadoresDelPeriodo(c, null, v, inicio);
                Dictionary<string, NominaMotor.Parametro> parametros = null;
                string errorParametros = null;
                if (!calculado && ids.Count > 0)
                    try { parametros = Parametros(c, null, inicio); }
                    catch (InvalidOperationException ex) { errorParametros = ex.Message; }
                foreach (int id in ids)
                {
                    var fila = new ListaMensualFila { EmpleadoId = id, Estado = calculado ? "CALCULADO" : "PREPARACIÓN" };
                    using (var qE = Comando(c, null, "SELECT Nombres, Apellidos, Identificacion FROM dbo.NominaEmpleado WHERE Id=@e"))
                    {
                        P(qE, "@e", id);
                        using (var rE = qE.ExecuteReader()) if (rE.Read()) {
                            fila.Nombres = S(rE, "Nombres");
                            fila.Apellidos = S(rE, "Apellidos");
                            fila.Identificacion = S(rE, "Identificacion");
                        }
                    }
                    if (calculado)
                    {
                        using (var q = Comando(c, null, "SELECT DiasComputables,DiasRemunerados,DiasAusencia" +
                            " FROM dbo.NominaPeriodoEmpleado WHERE IdClienteServicio=@v AND EmpleadoId=@e"))
                        {
                            P(q, "@v", v.Id); P(q, "@e", id);
                            using (var r = q.ExecuteReader()) if (r.Read()) {
                                fila.DiasComputables = D(r, "DiasComputables"); fila.DiasRemunerados = D(r, "DiasRemunerados");
                                fila.DiasAusencia = D(r, "DiasAusencia");
                            }
                        }
                    }
                    else
                    {
                        try
                        {
                            if (errorParametros != null) throw new InvalidOperationException(errorParametros);
                            int pe = PeriodoEmpleadoId(c, null, v, id, false);
                            var resultado = NominaMotor.Calcular(v.Anio, v.Mes, Configuraciones(c, null, id, inicio),
                                pe == 0 ? new List<NominaMotor.Novedad>() : Novedades(c, null, pe), parametros);
                            fila.DiasComputables = resultado.DiasComputables;
                            fila.DiasRemunerados = resultado.DiasRemunerados;
                            fila.DiasAusencia = resultado.DiasAusencia;
                        }
                        catch (InvalidOperationException ex) { fila.Estado = "REVISAR"; fila.Observacion = ex.Message; }
                    }
                    int peObs = PeriodoEmpleadoId(c, null, v, id, false);
                    if (peObs > 0)
                    {
                        using (var qObs = Comando(c, null, "SELECT TOP (1) Detalle FROM dbo.NominaNovedad WHERE PeriodoEmpleadoId=@pe AND Concepto='AUSENCIA' ORDER BY Id DESC"))
                        {
                            P(qObs, "@pe", peObs);
                            object o = qObs.ExecuteScalar();
                            if (o != null && o != DBNull.Value && string.IsNullOrEmpty(fila.Observacion))
                                fila.Observacion = o.ToString();
                        }
                    }
                    lista.Add(fila);
                }
            }
            return lista;
        }

        public static void GuardarDiasListaMensual(Venta v, int usuario, List<AjusteListaMensual> ajustes)
        {
            if (ajustes == null || ajustes.Count == 0) return;
            using (var c = Abrir()) using (var tx = c.BeginTransaction(IsolationLevel.Serializable))
            {
                AsegurarPeriodo(c, tx, v);
                DateTime inicio = new DateTime(v.Anio, v.Mes, 1);
                DateTime fin = inicio.AddMonths(1);
                decimal diasCalendario = (decimal)(fin - inicio).TotalDays;

                foreach (var a in ajustes)
                {
                    int pe = PeriodoEmpleadoId(c, tx, v, a.EmpleadoId, true);
                    var configs = Configuraciones(c, tx, a.EmpleadoId, inicio);
                    if (configs.Count == 0) continue;

                    decimal diasComputables = 0m;
                    foreach (var cfg in configs)
                    {
                        DateTime d = Max(inicio, cfg.Desde, cfg.FechaIngreso);
                        DateTime h = Min(fin, cfg.Hasta ?? fin, cfg.FechaSalida.HasValue ? cfg.FechaSalida.Value.AddDays(1) : fin);
                        if (h > d) diasComputables += (decimal)(h - d).TotalDays;
                    }
                    if (diasComputables <= 0) diasComputables = diasCalendario;

                    if (a.DiasTrabajados < 0 || a.DiasTrabajados > diasComputables)
                        throw new InvalidOperationException(string.Format(CultureInfo.InvariantCulture,
                            "Los días trabajados ({0}) deben estar entre 0 y {1}.", a.DiasTrabajados, diasComputables));

                    decimal diasAusenciaTotal = diasComputables - a.DiasTrabajados;

                    decimal diasAusenciaOtras = 0m;
                    using (var qOtras = Comando(c, tx,
                        "SELECT ISNULL(SUM(ISNULL(DiasAusencia,0) - ISNULL(DiasConfirmadosRemunerados,0)), 0)" +
                        " FROM dbo.NominaNovedad WHERE PeriodoEmpleadoId=@pe AND Concepto <> 'AUSENCIA'"))
                    {
                        P(qOtras, "@pe", pe);
                        object val = qOtras.ExecuteScalar();
                        if (val != null && val != DBNull.Value) diasAusenciaOtras = Convert.ToDecimal(val, CultureInfo.InvariantCulture);
                    }

                    decimal ausenciaListaMensual = Math.Max(0m, diasAusenciaTotal - diasAusenciaOtras);

                    using (var qDel = Comando(c, tx, "DELETE FROM dbo.NominaNovedad WHERE PeriodoEmpleadoId=@pe AND Concepto='AUSENCIA'"))
                    {
                        P(qDel, "@pe", pe);
                        qDel.ExecuteNonQuery();
                    }

                    string det = string.IsNullOrWhiteSpace(a.Observacion) ? null : a.Observacion.Trim();
                    if (ausenciaListaMensual > 0 || !string.IsNullOrEmpty(det))
                    {
                        using (var qIns = Comando(c, tx,
                            "INSERT dbo.NominaNovedad(PeriodoEmpleadoId,Concepto,Naturaleza,Cantidad,Horas,Dias,Importe,DiasAusencia," +
                            "DiasConfirmadosRemunerados,DiasCubiertosIess,ValorConfirmado,Detalle,Origen,Referencia,FechaAplicacion)" +
                            " VALUES(@pe,'AUSENCIA',NULL,NULL,NULL,@au,NULL,@au,NULL,NULL,NULL,@det,'LISTA_MENSUAL',NULL,@fecha)"))
                        {
                            P(qIns, "@pe", pe);
                            P(qIns, "@au", ausenciaListaMensual);
                            P(qIns, "@det", DbTexto(det ?? "Ajuste de días desde Lista Mensual"));
                            P(qIns, "@fecha", inicio);
                            qIns.ExecuteNonQuery();
                        }
                    }

                    using (var qUpd = Comando(c, tx,
                        "UPDATE dbo.NominaPeriodoEmpleado SET DiasComputables=@comp, DiasRemunerados=@rem, DiasAusencia=@aus WHERE Id=@pe"))
                    {
                        P(qUpd, "@comp", diasComputables);
                        P(qUpd, "@rem", a.DiasTrabajados);
                        P(qUpd, "@aus", diasAusenciaTotal);
                        P(qUpd, "@pe", pe);
                        qUpd.ExecuteNonQuery();
                    }
                }

                Invalidar(c, tx, v.Id);
                Evento(c, tx, v.Id, usuario, "GUARDADO", Revision(c, tx, v.Id), "Días trabajados guardados desde Lista Mensual; cálculo pendiente de recálculo.");
                Cliente360ActividadService.RegistrarVenta(tx.Connection, tx, v.Id, usuario, "Días de nómina actualizados"); tx.Commit();
            }
        }

        public static List<FilaListaAnual> ObtenerListaAnual(int cliente, int anio)
        {
            var lista = new List<FilaListaAnual>();
            using (var c = Abrir()) using (var q = Comando(c, null,
                "SELECT pe.IdClienteServicio AS VentaId, p.Mes, pe.EmpleadoId," +
                " pe.Apellidos + ' ' + pe.Nombres AS Trabajador, pe.Identificacion," +
                " pe.DiasRemunerados, p.Estado," +
                " (SELECT TOP (1) n.Detalle FROM dbo.NominaNovedad n WHERE n.PeriodoEmpleadoId=pe.Id AND n.Concepto='AUSENCIA' ORDER BY n.Id DESC) AS Observacion" +
                " FROM dbo.NominaPeriodo p" +
                " JOIN dbo.NominaPeriodoEmpleado pe ON pe.IdClienteServicio=p.IdClienteServicio" +
                " WHERE p.ClienteId=@c AND p.Anio=@a AND p.ServicioId IN (85,86,87)" +
                " ORDER BY pe.Apellidos, pe.Nombres, p.Mes"))
            {
                P(q, "@c", cliente); P(q, "@a", anio);
                using (var r = q.ExecuteReader()) while (r.Read())
                {
                    lista.Add(new FilaListaAnual {
                        VentaId = I(r, "VentaId"), Mes = I(r, "Mes"), EmpleadoId = I(r, "EmpleadoId"),
                        Trabajador = S(r, "Trabajador"), Identificacion = S(r, "Identificacion"),
                        DiasRemunerados = D(r, "DiasRemunerados"), Observacion = S(r, "Observacion"),
                        Estado = S(r, "Estado")
                    });
                }
            }
            return lista;
        }

        // Solo resultados persistidos de ventas de Nómina del mismo cliente y año.
        public static List<HoraIess> ObtenerHorasIessAnual(int cliente, int anio)
        {
            var lista = new List<HoraIess>();
            using (var c = Abrir()) using (var q = Comando(c, null,
                "SELECT pe.IdClienteServicio AS VentaId,p.Mes,pe.EmpleadoId,pe.Apellidos,pe.Nombres," +
                "pe.Identificacion,r.Concepto,SUM(r.Importe) AS Importe" +
                " FROM dbo.NominaPeriodo p JOIN dbo.NominaPeriodoEmpleado pe ON pe.IdClienteServicio=p.IdClienteServicio" +
                " JOIN dbo.NominaResultadoConcepto r ON r.PeriodoEmpleadoId=pe.Id" +
                " WHERE p.ClienteId=@c AND p.Anio=@a AND p.Estado IN ('CALCULADO','CERRADO')" +
                " AND p.ServicioId IN (85,86,87) AND r.Concepto IN ('HORA_50','HORA_100')" +
                " GROUP BY pe.IdClienteServicio,p.Mes,pe.EmpleadoId,pe.Apellidos,pe.Nombres,pe.Identificacion,r.Concepto" +
                " ORDER BY pe.Apellidos,pe.Nombres,p.Mes,pe.IdClienteServicio,r.Concepto"))
            {
                P(q, "@c", cliente); P(q, "@a", anio);
                using (var r = q.ExecuteReader()) while (r.Read()) lista.Add(new HoraIess {
                    VentaId = I(r, "VentaId"), Mes = I(r, "Mes"), EmpleadoId = I(r, "EmpleadoId"),
                    Trabajador = S(r, "Apellidos") + " " + S(r, "Nombres"), Identificacion = S(r, "Identificacion"),
                    Concepto = S(r, "Concepto"), Importe = D(r, "Importe") ?? 0m });
            }
            return lista;
        }

        public static void GuardarNovedad(Venta v, int usuario, NovedadDatos n)
        {
            GuardarNovedades(v, usuario, new[] { n });
        }

        public static void GuardarNovedades(Venta v, int usuario, IEnumerable<NovedadDatos> datos)
        {
            var novedades = datos == null ? new List<NovedadDatos>() : datos.ToList();
            if (novedades.Count == 0) throw new InvalidOperationException("Ingrese al menos un valor.");
            foreach (var novedad in novedades) ValidarNovedad(v, novedad);
            using (var c = Abrir()) using (var tx = c.BeginTransaction(IsolationLevel.Serializable))
            {
                AsegurarPeriodo(c, tx, v);
                foreach (var n in novedades)
                {
                    int pe = PeriodoEmpleadoId(c, tx, v, n.EmpleadoId, true);
                    using (var q = Comando(c, tx,
                    "INSERT dbo.NominaNovedad(PeriodoEmpleadoId,Concepto,Naturaleza,Cantidad,Horas,Dias,Importe,DiasAusencia," +
                    "DiasConfirmadosRemunerados,DiasCubiertosIess,ValorConfirmado,Detalle,Origen,Referencia,FechaAplicacion)" +
                    " VALUES(@pe,@co,@na,@ca,@ho,@di,@im,@au,@rem,@cub,@val,@det,'ANALISIS',@ref,@fecha)"))
                    {
                        ParametrosNovedad(q, n, pe); q.ExecuteNonQuery();
                    }
                }
                Invalidar(c, tx, v.Id);
                Evento(c, tx, v.Id, usuario, "GUARDADO", Revision(c, tx, v.Id), "Novedad registrada; cálculo pendiente de recálculo.");
                Cliente360ActividadService.RegistrarVenta(tx.Connection, tx, v.Id, usuario, "Novedades de nómina guardadas"); tx.Commit();
            }
        }

        public static Tuple<decimal, decimal, decimal> ObtenerFactoresSobretiempo(Venta v)
        {
            using (var c = Abrir())
            {
                var p = Parametros(c, null, new DateTime(v.Anio, v.Mes, 1));
                string[] claves = { "HORAS_MENSUALES_POR_HORA_SEMANAL", "FACTOR_HORA_50", "FACTOR_HORA_100" };
                var valores = claves.Select(k => p.ContainsKey(k) ? p[k].Valor : 0m).ToArray();
                return Tuple.Create(valores[0], valores[1], valores[2]);
            }
        }

        private static void ValidarNovedad(Venta v, NovedadDatos n)
        {
            if (n == null || n.EmpleadoId <= 0) throw new InvalidOperationException("Seleccione un trabajador.");
            string[] permitidos = { "COMISION", "BONO", "ALIMENTACION", "HORA_50", "HORA_100", "HORA_25",
                "PRESTAMO_HIPOTECARIO", "PRESTAMO_QUIROGRAFARIO", "ANTICIPO", "OTRO_DESCUENTO",
                "IMPUESTO_RENTA", "RETENCION_JUDICIAL", "AUSENCIA", "PERMISO_MEDICO" };
            if (!permitidos.Contains(n.Concepto)) throw new InvalidOperationException("Concepto no permitido.");
            foreach (decimal? valor in new[] { n.Cantidad,n.Horas,n.Dias,n.Importe,n.DiasAusencia,
                n.DiasConfirmadosRemunerados,n.DiasCubiertosIess,n.ValorConfirmado })
                if (valor < 0m) throw new InvalidOperationException("Las novedades no aceptan valores negativos.");
            if (n.Concepto == "HORA_25" && n.Importe.GetValueOrDefault() != 0m)
                throw new InvalidOperationException("La hora 25 % está pendiente de definición y no admite importe.");
            if (n.Concepto == "BONO" && n.Naturaleza != "REMUNERATIVO" && n.Naturaleza != "NO_REMUNERATIVO")
                throw new InvalidOperationException("Clasifique el bono.");
            if (n.Concepto == "ALIMENTACION" && n.Naturaleza != "REMUNERACION" &&
                n.Naturaleza != "REEMBOLSO" && n.Naturaleza != "ESPECIE_TERCERO")
                throw new InvalidOperationException("Clasifique la alimentación.");
            if (n.FechaAplicacion.HasValue && (n.FechaAplicacion.Value.Year != v.Anio || n.FechaAplicacion.Value.Month != v.Mes))
                throw new InvalidOperationException("La fecha de la novedad debe pertenecer al mes activo.");
            if ((n.Concepto == "AUSENCIA" || n.Concepto == "PERMISO_MEDICO") &&
                (!n.FechaAplicacion.HasValue || string.IsNullOrWhiteSpace(n.Detalle)))
                throw new InvalidOperationException("El ajuste de días requiere fecha y motivo / observación.");
        }

        private static void ParametrosNovedad(SqlCommand q, NovedadDatos n, int pe)
        {
            P(q, "@pe", pe); P(q, "@co", n.Concepto); P(q, "@na", DbTexto(n.Naturaleza));
            P(q, "@ca", (object)n.Cantidad ?? DBNull.Value); P(q, "@ho", (object)n.Horas ?? DBNull.Value);
            P(q, "@di", (object)n.Dias ?? DBNull.Value); P(q, "@im", (object)n.Importe ?? DBNull.Value);
            P(q, "@au", (object)n.DiasAusencia ?? DBNull.Value);
            P(q, "@rem", (object)n.DiasConfirmadosRemunerados ?? DBNull.Value);
            P(q, "@cub", (object)n.DiasCubiertosIess ?? DBNull.Value);
            P(q, "@val", (object)n.ValorConfirmado ?? DBNull.Value);
            P(q, "@det", DbTexto(n.Detalle)); P(q, "@ref", DbTexto(n.Referencia));
            P(q, "@fecha", (object)n.FechaAplicacion ?? DBNull.Value);
        }

        public static void ActualizarNovedad(Venta v, int usuario, NovedadDatos n)
        {
            ValidarNovedad(v, n);
            if (n.Id <= 0) throw new InvalidOperationException("Novedad inválida.");
            using (var c = Abrir()) using (var tx = c.BeginTransaction(IsolationLevel.Serializable))
            {
                AsegurarPeriodo(c, tx, v);
                int pe = PeriodoEmpleadoId(c, tx, v, n.EmpleadoId, true);
                using (var q = Comando(c, tx,
                    "UPDATE n SET PeriodoEmpleadoId=@pe,Concepto=@co,Naturaleza=@na,Cantidad=@ca,Horas=@ho," +
                    "Dias=@di,Importe=@im,DiasAusencia=@au,DiasConfirmadosRemunerados=@rem," +
                    "DiasCubiertosIess=@cub,ValorConfirmado=@val,Detalle=@det,Referencia=@ref,FechaAplicacion=@fecha" +
                    " FROM dbo.NominaNovedad n JOIN dbo.NominaPeriodoEmpleado anterior ON anterior.Id=n.PeriodoEmpleadoId" +
                    " WHERE n.Id=@id AND anterior.IdClienteServicio=@venta"))
                {
                    ParametrosNovedad(q, n, pe); P(q, "@id", n.Id); P(q, "@venta", v.Id);
                    if (q.ExecuteNonQuery() != 1) throw new InvalidOperationException("No se encontró la novedad en esta venta.");
                }
                Invalidar(c, tx, v.Id);
                Evento(c, tx, v.Id, usuario, "GUARDADO", Revision(c, tx, v.Id), "Novedad actualizada; cálculo pendiente de recálculo.");
                Cliente360ActividadService.RegistrarVenta(tx.Connection, tx, v.Id, usuario, "Novedad de nómina actualizada"); tx.Commit();
            }
        }

        public static void EliminarNovedad(Venta v, int usuario, long novedadId)
        {
            using (var c = Abrir()) using (var tx = c.BeginTransaction(IsolationLevel.Serializable))
            {
                AsegurarPeriodo(c, tx, v);
                using (var q = Comando(c, tx,
                    "DELETE n FROM dbo.NominaNovedad n JOIN dbo.NominaPeriodoEmpleado pe ON pe.Id=n.PeriodoEmpleadoId" +
                    " WHERE n.Id=@n AND pe.IdClienteServicio=@v"))
                { P(q, "@n", novedadId); P(q, "@v", v.Id);
                    if (q.ExecuteNonQuery() != 1) throw new InvalidOperationException("No se encontró la novedad en esta venta."); }
                Invalidar(c, tx, v.Id);
                Evento(c, tx, v.Id, usuario, "GUARDADO", Revision(c, tx, v.Id), "Novedad eliminada; cálculo pendiente de recálculo.");
                Cliente360ActividadService.RegistrarVenta(tx.Connection, tx, v.Id, usuario, "Novedad de nómina eliminada"); tx.Commit();
            }
        }

        private static List<NominaMotor.Configuracion> Configuraciones(SqlConnection c, SqlTransaction tx, int empleado, DateTime inicio)
        {
            DateTime fin = inicio.AddMonths(1);
            var lista = new List<NominaMotor.Configuracion>();
            using (var q = Comando(c, tx,
                "SELECT Id,Desde,Hasta,FechaIngreso,FechaSalida,SueldoAplicable,HorasSemanales,AfiliadoIess," +
                " ModalidadD13,ModalidadD14,ModalidadFondo,RegionD14,OtroEmpleadorTiempoCompleto," +
                " BaseMinimaIessOcupacional FROM dbo.NominaConfiguracionEmpleado" +
                " WHERE EmpleadoId=@e AND Desde<@fin AND (Hasta IS NULL OR Hasta>@inicio) ORDER BY Desde"))
            { P(q, "@e", empleado); P(q, "@inicio", inicio); P(q, "@fin", fin);
                using (var r = q.ExecuteReader()) while (r.Read()) lista.Add(new NominaMotor.Configuracion {
                    Id = I(r, "Id"), Desde = DT(r, "Desde").Value, Hasta = DT(r, "Hasta"),
                    FechaIngreso = DT(r, "FechaIngreso").Value, FechaSalida = DT(r, "FechaSalida"),
                    SueldoAplicable = D(r, "SueldoAplicable") ?? 0m, HorasSemanales = D(r, "HorasSemanales") ?? 0m,
                    AfiliadoIess = B(r, "AfiliadoIess"),
                    OtroEmpleadorTiempoCompleto = IN(r, "OtroEmpleadorTiempoCompleto").HasValue ? B(r, "OtroEmpleadorTiempoCompleto") : (bool?)null,
                    BaseMinimaIessOcupacional = D(r, "BaseMinimaIessOcupacional"),
                    ModalidadD13 = S(r, "ModalidadD13"),
                    ModalidadD14 = S(r, "ModalidadD14"), ModalidadFondo = S(r, "ModalidadFondo"),
                    RegionD14 = S(r, "RegionD14") }); }
            return lista;
        }

        private static Dictionary<string, NominaMotor.Parametro> Parametros(SqlConnection c, SqlTransaction tx, DateTime inicio)
        {
            DateTime fin = inicio.AddMonths(1);
            var lista = new Dictionary<string, NominaMotor.Parametro>(StringComparer.OrdinalIgnoreCase);
            using (var q = Comando(c, tx,
                "SELECT Id,Clave,ValorDecimal,Version,Fuente FROM dbo.NominaParametroVigente" +
                " WHERE Regimen='PRIVADO_CT' AND Ambito='GENERAL' AND TipoValor='DECIMAL'" +
                " AND Desde<=@inicio AND (Hasta IS NULL OR Hasta>=@fin)"))
            { P(q, "@inicio", inicio); P(q, "@fin", fin);
                using (var r = q.ExecuteReader()) while (r.Read())
                {
                    string clave = S(r, "Clave");
                    if (lista.ContainsKey(clave)) throw new InvalidOperationException("Hay parámetros vigentes duplicados: " + clave);
                    lista.Add(clave, new NominaMotor.Parametro { Id = I(r, "Id"), Clave = clave,
                        Valor = D(r, "ValorDecimal") ?? 0m, Version = S(r, "Version"), Fuente = S(r, "Fuente") });
                } }
            return lista;
        }

        private static List<NominaMotor.Novedad> Novedades(SqlConnection c, SqlTransaction tx, int periodoEmpleado)
        {
            var lista = new List<NominaMotor.Novedad>();
            using (var q = Comando(c, tx,
                "SELECT Concepto,Naturaleza,Cantidad,Horas,Dias,Importe,DiasAusencia,DiasConfirmadosRemunerados," +
                "DiasCubiertosIess,ValorConfirmado,Detalle,Referencia,FechaAplicacion FROM dbo.NominaNovedad WHERE PeriodoEmpleadoId=@id ORDER BY Id"))
            { P(q, "@id", periodoEmpleado); using (var r = q.ExecuteReader()) while (r.Read())
                lista.Add(new NominaMotor.Novedad { Concepto = S(r, "Concepto"), Naturaleza = S(r, "Naturaleza"),
                    Cantidad = D(r, "Cantidad"), Horas = D(r, "Horas"), Dias = D(r, "Dias"), Importe = D(r, "Importe"),
                    DiasAusencia = D(r, "DiasAusencia"), DiasConfirmadosRemunerados = D(r, "DiasConfirmadosRemunerados"),
                    DiasCubiertosIess = D(r, "DiasCubiertosIess"), ValorConfirmado = D(r, "ValorConfirmado"),
                    Detalle = S(r, "Detalle"), Referencia = S(r, "Referencia"), FechaAplicacion = DT(r, "FechaAplicacion") }); }
            return lista;
        }

        private static List<int> TrabajadoresDelPeriodo(SqlConnection c, SqlTransaction tx, Venta v, DateTime inicio)
        {
            var ids = new List<int>();
            using (var q = Comando(c, tx,
                "SELECT DISTINCT e.Id FROM dbo.NominaEmpleado e JOIN dbo.NominaConfiguracionEmpleado x ON x.EmpleadoId=e.Id" +
                " WHERE e.ClienteId=@c AND x.Desde<@fin AND (x.Hasta IS NULL OR x.Hasta>@inicio)" +
                " AND x.FechaIngreso<@fin AND (x.FechaSalida IS NULL OR x.FechaSalida>=@inicio) ORDER BY e.Id"))
            { P(q, "@c", v.ClienteId); P(q, "@inicio", inicio); P(q, "@fin", inicio.AddMonths(1));
                using (var r = q.ExecuteReader()) while (r.Read()) ids.Add(r.GetInt32(0)); }
            return ids;
        }

        public static List<int> ObtenerTrabajadoresDelPeriodo(Venta v)
        {
            using (var c = Abrir()) return TrabajadoresDelPeriodo(c, null, v, new DateTime(v.Anio, v.Mes, 1));
        }

        private static void VerificarSinTrabajadoresHuerfanos(SqlConnection c, SqlTransaction tx, Venta v, IList<int> activos)
        {
            using (var q = Comando(c, tx,
                "SELECT DISTINCT pe.EmpleadoId FROM dbo.NominaPeriodoEmpleado pe" +
                " WHERE pe.IdClienteServicio=@v AND EXISTS(SELECT 1 FROM dbo.NominaNovedad n WHERE n.PeriodoEmpleadoId=pe.Id)"))
            { P(q, "@v", v.Id); using (var r = q.ExecuteReader()) while (r.Read())
                if (!activos.Contains(r.GetInt32(0)))
                    throw new InvalidOperationException("Un trabajador con novedades ya no tiene configuración laboral vigente. Revise el período antes de calcular."); }
        }

        public static void CalcularPeriodo(Venta v, int usuario)
        {
            using (var c = Abrir()) using (var tx = c.BeginTransaction(IsolationLevel.Serializable))
            {
                AsegurarPeriodo(c, tx, v);
                DateTime inicio = new DateTime(v.Anio, v.Mes, 1);
                var ids = TrabajadoresDelPeriodo(c, tx, v, inicio);
                if (ids.Count == 0) throw new InvalidOperationException("Agregue al menos un trabajador con configuración vigente.");
                VerificarSinTrabajadoresHuerfanos(c, tx, v, ids);
                var parametros = Parametros(c, tx, inicio);
                var serializador = new JavaScriptSerializer { MaxJsonLength = 2097152 };
                using (var q = Comando(c, tx,
                    "DELETE r FROM dbo.NominaResultadoConcepto r JOIN dbo.NominaPeriodoEmpleado pe ON pe.Id=r.PeriodoEmpleadoId" +
                    " WHERE pe.IdClienteServicio=@v")) { P(q, "@v", v.Id); q.ExecuteNonQuery(); }
                using (var q = Comando(c, tx,
                    "DELETE pe FROM dbo.NominaPeriodoEmpleado pe WHERE pe.IdClienteServicio=@v" +
                    " AND NOT EXISTS(SELECT 1 FROM dbo.NominaNovedad n WHERE n.PeriodoEmpleadoId=pe.Id)" +
                    " AND NOT EXISTS(SELECT 1 FROM dbo.NominaEvento ev WHERE ev.PeriodoEmpleadoId=pe.Id)" +
                    " AND NOT EXISTS(SELECT 1 FROM dbo.NominaConfiguracionEmpleado x WHERE x.EmpleadoId=pe.EmpleadoId" +
                    " AND x.Desde<@fin AND (x.Hasta IS NULL OR x.Hasta>@inicio)" +
                    " AND x.FechaIngreso<@fin AND (x.FechaSalida IS NULL OR x.FechaSalida>=@inicio))"))
                { P(q, "@v", v.Id); P(q, "@inicio", inicio); P(q, "@fin", inicio.AddMonths(1)); q.ExecuteNonQuery(); }
                foreach (int empleado in ids)
                {
                    int pe = PeriodoEmpleadoId(c, tx, v, empleado, true);
                    var configs = Configuraciones(c, tx, empleado, inicio);
                    var novedades = Novedades(c, tx, pe);
                    var resultado = NominaMotor.Calcular(v.Anio, v.Mes, configs, novedades, parametros);
                    DateTime fin = inicio.AddMonths(1);
                    var vigente = configs.Last(x =>
                        new[] { inicio, x.Desde, x.FechaIngreso }.Max() <
                        new[] { fin, x.Hasta ?? fin, x.FechaSalida.HasValue ? x.FechaSalida.Value.AddDays(1) : fin }.Min());
                    using (var q = Comando(c, tx,
                        "UPDATE pe SET TipoIdentificacion=e.TipoIdentificacion,Identificacion=e.Identificacion,Nombres=e.Nombres," +
                        "Apellidos=e.Apellidos,Departamento=x.Departamento,Cargo=x.Cargo,Regimen=x.Regimen," +
                        "FechaIngreso=x.FechaIngreso,FechaSalida=x.FechaSalida,SueldoReferencialCompleto=x.SueldoReferencialCompleto," +
                        "SueldoAplicable=x.SueldoAplicable,HorasSemanales=x.HorasSemanales,HorasJornadaDiaria=x.HorasJornadaDiaria," +
                        "AfiliadoIess=x.AfiliadoIess,DiasComputables=@dias,DiasRemunerados=@pagados,DiasAusencia=@ausencias," +
                        "ModalidadD13=x.ModalidadD13,ModalidadD14=x.ModalidadD14,ModalidadFondo=x.ModalidadFondo," +
                        "RegionD14=x.RegionD14,ConfiguracionSnapshotJson=@config,ParametrosSnapshotJson=@params," +
                        "VersionMotor=@motor,CapturadoEn=SYSUTCDATETIME()" +
                        " FROM dbo.NominaPeriodoEmpleado pe JOIN dbo.NominaEmpleado e ON e.Id=pe.EmpleadoId" +
                        " JOIN dbo.NominaConfiguracionEmpleado x ON x.Id=@configId WHERE pe.Id=@pe"))
                    {
                        P(q, "@dias", resultado.DiasComputables); P(q, "@pagados", resultado.DiasRemunerados);
                        P(q, "@ausencias", resultado.DiasAusencia);
                        P(q, "@config", serializador.Serialize(configs)); P(q, "@params", serializador.Serialize(parametros.Values.ToList()));
                        P(q, "@motor", NominaMotor.Version); P(q, "@configId", vigente.Id); P(q, "@pe", pe); q.ExecuteNonQuery();
                    }
                    foreach (var linea in resultado.Lineas)
                    {
                        using (var q = Comando(c, tx,
                            "INSERT dbo.NominaResultadoConcepto(PeriodoEmpleadoId,Linea,Concepto,TipoResultado,Cantidad,Base,TasaFactor," +
                            "Importe,AfectaIess,AfectaD13,AfectaD14,AfectaFondo,ReglaAplicada,VersionRegla,ParametroVigenteId,Detalle)" +
                            " VALUES(@pe,@linea,@concepto,@tipo,@cantidad,@base,@tasa,@importe,@iess,@d13,@d14,@fondo,@regla,@version,@param,@detalle)"))
                        {
                            P(q, "@pe", pe); P(q, "@linea", linea.Numero); P(q, "@concepto", linea.Concepto);
                            P(q, "@tipo", linea.Tipo); P(q, "@cantidad", (object)linea.Cantidad ?? DBNull.Value);
                            P(q, "@base", (object)linea.Base ?? DBNull.Value); P(q, "@tasa", (object)linea.Tasa ?? DBNull.Value);
                            P(q, "@importe", linea.Importe); P(q, "@iess", linea.AfectaIess); P(q, "@d13", linea.AfectaD13);
                            P(q, "@d14", linea.AfectaD14); P(q, "@fondo", linea.AfectaFondo); P(q, "@regla", linea.Regla);
                            P(q, "@version", linea.VersionRegla); P(q, "@param", (object)linea.ParametroId ?? DBNull.Value);
                            P(q, "@detalle", DbTexto(linea.Detalle)); q.ExecuteNonQuery();
                        }
                    }
                }
                using (var q = Comando(c, tx,
                    "UPDATE dbo.NominaPeriodo SET Estado='CALCULADO',VersionMotor=@motor,Revision=Revision+1," +
                    "ActualizadoEn=SYSUTCDATETIME() WHERE IdClienteServicio=@v"))
                { P(q, "@v", v.Id); P(q, "@motor", NominaMotor.Version); q.ExecuteNonQuery(); }
                Evento(c, tx, v.Id, usuario, "RECALCULO", Revision(c, tx, v.Id), "Cálculo server-side de todos los trabajadores.");
                Cliente360ActividadService.RegistrarVenta(tx.Connection, tx, v.Id, usuario, "Nómina calculada"); tx.Commit();
            }
        }

        public static List<RolEmpleado> ObtenerRoles(int venta)
        {
            using (var c = Abrir())
            {
                var lista = ObtenerRoles(c, null, venta);
                if (lista.Count > 0) return lista;

                try
                {
                    var v = ObtenerVenta(venta);
                    DateTime inicio = new DateTime(v.Anio, v.Mes, 1);
                    var ids = TrabajadoresDelPeriodo(c, null, v, inicio);
                    if (ids.Count == 0) return lista;

                    var parametros = Parametros(c, null, inicio);
                    var empleados = ObtenerEmpleados(v.ClienteId, v.Anio, v.Mes);

                    foreach (int empId in ids)
                    {
                        int pe = PeriodoEmpleadoId(c, null, v, empId, false);
                        var configs = Configuraciones(c, null, empId, inicio);
                        if (configs.Count == 0) continue;
                        var novedades = pe > 0 ? Novedades(c, null, pe) : new List<NominaMotor.Novedad>();
                        var resultado = NominaMotor.Calcular(v.Anio, v.Mes, configs, novedades, parametros);

                        var emp = empleados.FirstOrDefault(x => x.Id == empId);
                        DateTime fin = inicio.AddMonths(1);
                        var vigente = configs.Last(x =>
                            Max(inicio, x.Desde, x.FechaIngreso) <
                            Min(fin, x.Hasta ?? fin, x.FechaSalida.HasValue ? x.FechaSalida.Value.AddDays(1) : fin));

                        var cfg = emp != null ? emp.Configuracion : null;
                        var rol = new RolEmpleado {
                            EmpleadoId = empId,
                            Nombres = emp != null ? emp.Nombres : "",
                            Apellidos = emp != null ? emp.Apellidos : "",
                            Identificacion = emp != null ? emp.Identificacion : "",
                            Cargo = cfg != null ? cfg.Cargo : "",
                            Departamento = cfg != null ? cfg.Departamento : "",
                            FechaIngreso = cfg != null ? (DateTime?)cfg.FechaIngreso : null,
                            Regimen = cfg != null ? cfg.Regimen : "Código del Trabajo privado",
                            Dias = resultado.DiasRemunerados,
                            Lineas = resultado.Lineas
                        };
                        rol.Ingresos = rol.Lineas.Where(x => x.Tipo == "INGRESO").Sum(x => x.Importe);
                        rol.Egresos = rol.Lineas.Where(x => x.Tipo == "EGRESO").Sum(x => x.Importe);
                        rol.Liquido = rol.Ingresos - rol.Egresos;
                        lista.Add(rol);
                    }
                }
                catch { }
                return lista;
            }
        }

        private static List<RolEmpleado> ObtenerRoles(SqlConnection c, SqlTransaction tx, int venta)
        {
            var lista = new List<RolEmpleado>();
            // Usar la misma conexión durante el cierre evita esperar el bloqueo del período.
            {
                using (var q = Comando(c, tx,
                    "SELECT pe.Id,pe.EmpleadoId,pe.Nombres,pe.Apellidos,pe.Identificacion,pe.Cargo,pe.Departamento,pe.FechaIngreso,pe.Regimen," +
                    "pe.DiasRemunerados FROM dbo.NominaPeriodoEmpleado pe JOIN dbo.NominaPeriodo p" +
                    " ON p.IdClienteServicio=pe.IdClienteServicio WHERE pe.IdClienteServicio=@v" +
                    " AND p.Estado IN ('CALCULADO','CERRADO') AND EXISTS(SELECT 1 FROM dbo.NominaResultadoConcepto r" +
                    " WHERE r.PeriodoEmpleadoId=pe.Id) ORDER BY pe.Apellidos,pe.Nombres,pe.Id"))
                { P(q, "@v", venta); using (var r = q.ExecuteReader()) while (r.Read())
                    lista.Add(new RolEmpleado { EmpleadoId = I(r, "EmpleadoId"), Nombres = S(r, "Nombres"),
                        Apellidos = S(r, "Apellidos"), Identificacion = S(r, "Identificacion"),
                        Cargo = S(r, "Cargo"), Departamento = S(r, "Departamento"),
                        FechaIngreso = DT(r, "FechaIngreso"), Regimen = S(r, "Regimen"),
                        Dias = D(r, "DiasRemunerados") ?? 0m }); }
                foreach (var rol in lista)
                {
                    using (var q = Comando(c, tx,
                        "SELECT r.Linea,r.Concepto,r.TipoResultado,r.Cantidad,r.Base,r.TasaFactor,r.Importe," +
                        "r.AfectaIess,r.AfectaD13,r.AfectaD14,r.AfectaFondo,r.ReglaAplicada,r.VersionRegla," +
                        "r.ParametroVigenteId,r.Detalle FROM dbo.NominaResultadoConcepto r" +
                        " JOIN dbo.NominaPeriodoEmpleado pe ON pe.Id=r.PeriodoEmpleadoId" +
                        " WHERE pe.IdClienteServicio=@v AND pe.EmpleadoId=@e ORDER BY r.Linea"))
                    { P(q, "@v", venta); P(q, "@e", rol.EmpleadoId);
                        using (var r = q.ExecuteReader()) while (r.Read()) rol.Lineas.Add(new NominaMotor.Linea {
                            Numero = I(r, "Linea"), Concepto = S(r, "Concepto"), Tipo = S(r, "TipoResultado"),
                            Cantidad = D(r, "Cantidad"), Base = D(r, "Base"), Tasa = D(r, "TasaFactor"),
                            Importe = D(r, "Importe") ?? 0m, AfectaIess = B(r, "AfectaIess"), AfectaD13 = B(r, "AfectaD13"),
                            AfectaD14 = B(r, "AfectaD14"), AfectaFondo = B(r, "AfectaFondo"),
                            Regla = S(r, "ReglaAplicada"), VersionRegla = S(r, "VersionRegla"),
                            ParametroId = IN(r, "ParametroVigenteId"), Detalle = S(r, "Detalle") }); }
                    rol.Ingresos = rol.Lineas.Where(x => x.Tipo == "INGRESO").Sum(x => x.Importe);
                    rol.Egresos = rol.Lineas.Where(x => x.Tipo == "EGRESO").Sum(x => x.Importe);
                    rol.Liquido = rol.Ingresos - rol.Egresos;
                }
            }
            return lista;
        }

        public static void CerrarPeriodo(Venta v, int usuario)
        {
            // El servidor recalcula antes del cierre; nunca usa importes enviados por el navegador.
            CalcularPeriodo(v, usuario);
            using (var c = Abrir()) using (var tx = c.BeginTransaction(IsolationLevel.Serializable))
            {
                VerificarEditable(c, tx, v);
                using (var q = Comando(c, tx,
                    "SELECT Estado,VersionMotor FROM dbo.NominaPeriodo WITH (UPDLOCK,HOLDLOCK) WHERE IdClienteServicio=@v"))
                { P(q, "@v", v.Id); using (var r = q.ExecuteReader())
                    { if (!r.Read() || S(r, "Estado") != "CALCULADO" || S(r, "VersionMotor") != NominaMotor.Version)
                        throw new InvalidOperationException("Calcule la nómina con la versión vigente antes de cerrar."); } }
                int trabajadores, resultados, sinSnapshot;
                using (var q = Comando(c, tx,
                    "SELECT COUNT(*),SUM(CASE WHEN r.PeriodoEmpleadoId IS NOT NULL THEN 1 ELSE 0 END)," +
                    "SUM(CASE WHEN pe.ConfiguracionSnapshotJson IS NULL OR pe.ParametrosSnapshotJson IS NULL" +
                    " OR pe.VersionMotor IS NULL THEN 1 ELSE 0 END)" +
                    " FROM dbo.NominaPeriodoEmpleado pe LEFT JOIN" +
                    " (SELECT DISTINCT PeriodoEmpleadoId FROM dbo.NominaResultadoConcepto) r ON r.PeriodoEmpleadoId=pe.Id" +
                    " WHERE pe.IdClienteServicio=@v"))
                { P(q, "@v", v.Id); using (var r = q.ExecuteReader())
                    { r.Read(); trabajadores = r.IsDBNull(0) ? 0 : r.GetInt32(0);
                        resultados = r.IsDBNull(1) ? 0 : r.GetInt32(1); sinSnapshot = r.IsDBNull(2) ? 0 : r.GetInt32(2); } }
                if (trabajadores == 0 || trabajadores != resultados || sinSnapshot != 0)
                    throw new InvalidOperationException("No todos los trabajadores tienen resultados y snapshot completos.");
                var roles = ObtenerRoles(c, tx, v.Id);
                if (roles.Count != trabajadores || roles.Any(x => x.Liquido < 0m))
                    throw new InvalidOperationException("Los roles individuales no concilian.");
                decimal ingresos = roles.Sum(x => x.Ingresos), egresos = roles.Sum(x => x.Egresos), liquido = roles.Sum(x => x.Liquido);
                if (liquido != ingresos - egresos)
                    throw new InvalidOperationException("El rol general no concilia con los individuales.");
                using (var q = Comando(c, tx,
                    "UPDATE dbo.NominaPeriodo SET Estado='CERRADO',CerradoEn=SYSUTCDATETIME(),CerradoPor=@u," +
                    "ActualizadoEn=SYSUTCDATETIME() WHERE IdClienteServicio=@v AND Estado='CALCULADO'"))
                { P(q, "@v", v.Id); P(q, "@u", usuario);
                    if (q.ExecuteNonQuery() != 1) throw new InvalidOperationException("El período cambió durante el cierre."); }
                Evento(c, tx, v.Id, usuario, "CIERRE", Revision(c, tx, v.Id),
                    string.Format(CultureInfo.InvariantCulture, "Trabajadores={0}; Ingresos={1:F2}; Egresos={2:F2}; Líquido={3:F2}; Motor={4}",
                        trabajadores, ingresos, egresos, liquido, NominaMotor.Version));
                Cliente360ActividadService.RegistrarVenta(tx.Connection, tx, v.Id, usuario, "Período de nómina cerrado"); tx.Commit();
            }
        }
    }
}
