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
    public sealed class DecimosCampo
    {
        public string Key { get; set; }
        public string Label { get; set; }
        public string Type { get; set; }
        public string Group { get; set; }
        public string[] Options { get; set; }
        public bool ReadOnly { get; set; }
        [ScriptIgnore] public int MaxLength { get; set; }
        [ScriptIgnore] public byte Precision { get; set; }
        [ScriptIgnore] public byte Scale { get; set; }

        public DecimosCampo(string key, string label, string type, string group, int maxLength = 0, byte precision = 0, byte scale = 0, bool readOnly = false, string[] options = null)
        { Key = key; Label = label; Type = type; Group = group; MaxLength = maxLength; Precision = precision; Scale = scale; ReadOnly = readOnly; Options = options; }
    }

    public sealed class DecimosTrabajador
    {
        public string Id { get; set; }
        public string Nombres { get; set; }
        public string Apellidos { get; set; }
        public string Identificacion { get; set; }
        public string CodigoOcupacion { get; set; }
        public string Discapacidad { get; set; }
        public Dictionary<string, string> Cuarto { get; set; }
        public Dictionary<string, string> Tercero { get; set; }
        public Dictionary<string, string> Rdep { get; set; }
    }

    public sealed class DecimosDocumento
    {
        public int Revision { get; set; }
        public int Anio { get; set; }
        public string RegionCuarto { get; set; }
        public string PatronoComplemento { get; set; }
        public string IdentificacionComplemento { get; set; }
        public string RepresentanteComplemento { get; set; }
        public string IdentificacionRepComplemento { get; set; }
        public string ClaveIessComplemento { get; set; }
        public string ClaveMrlComplemento { get; set; }
        public List<DecimosTrabajador> Trabajadores { get; set; } = new List<DecimosTrabajador>();
    }

    // Depende de GestionTributaria/Scripts/CrearLegalizacionDecimos.sql, que se ejecuta SOLO manualmente.
    // No crea ni modifica estructuras de base de datos durante una petición.
    public static class LegalizacionDecimosStore
    {
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
        private static readonly string[] SiNo = { "SI", "NO" };
        private static readonly string[] EnvioRdep = { "SI", "NO", "PENDIENTE CARGAR" };

        public static readonly DecimosCampo[] CamposCuarto = {
            new DecimosCampo("Dias", "Días laborados en el año", "number", "Cálculo", 0, 9, 4),
            new DecimosCampo("Horas", "Horas trabajadas a la semana", "number", "Cálculo", 0, 9, 4),
            new DecimosCampo("Mensualizado", "Décimo mensualizado", "select", "Cálculo", options: SiNo),
            new DecimosCampo("ValorPagar", "Valor a pagar", "money", "Cálculo", 0, 28, 12, true),
            new DecimosCampo("Discapacidad", "Discapacidad", "select", "Datos laborales", options: SiNo),
            new DecimosCampo("EstadoAnalisis", "Estado de análisis", "text", "Seguimiento", 250),
            new DecimosCampo("FechaEnvio", "Fecha de envío", "date", "Seguimiento"),
            new DecimosCampo("NumeroFormulario", "Número de formulario", "text", "Seguimiento", 100),
            new DecimosCampo("FechaCarga", "Fecha en que se cargó al sistema", "date", "Seguimiento"),
            new DecimosCampo("EnvioServicioCliente", "Envío de legalización a Servicio al Cliente", "text", "Seguimiento", 120),
            new DecimosCampo("FechaEnvioCliente", "Fecha de envío al cliente", "date", "Seguimiento"),
            new DecimosCampo("FechaSuspensionInicio", "Fecha de suspensión: inicio", "date", "Seguimiento"),
            new DecimosCampo("FechaSuspensionFin", "Fecha de suspensión: final", "date", "Seguimiento")
        };

        public static readonly DecimosCampo[] CamposTercero = {
            new DecimosCampo("Dias", "Días trabajados", "number", "Cálculo", 0, 9, 4),
            new DecimosCampo("GanadoAnio", "Total ganado en el período ($)", "money-input", "Cálculo", 0, 19, 6),
            new DecimosCampo("ValorPagadoMensualizado", "Retención / anticipos ($)", "money-input", "Cálculo", 0, 19, 6),
            new DecimosCampo("Mensualizado", "Décimo mensualizado", "select", "Cálculo", options: SiNo),
            new DecimosCampo("ValorPagar", "Valor a pagar", "money", "Cálculo", 0, 28, 12, true),
            new DecimosCampo("Discapacidad", "Discapacidad", "select", "Datos laborales", options: SiNo),
            new DecimosCampo("EstadoAnalisis", "Estado de análisis", "text", "Seguimiento", 250),
            new DecimosCampo("NumeroFormulario", "Número de formulario", "text", "Seguimiento", 100),
            new DecimosCampo("CargadoSistema", "Cargado al sistema", "text", "Seguimiento", 120),
            new DecimosCampo("EnvioServicioCliente", "Envío de legalización a Servicio al Cliente", "text", "Seguimiento", 120),
            new DecimosCampo("FechaEnvioCliente", "Fecha de envío al cliente", "date", "Seguimiento"),
            new DecimosCampo("Observaciones", "Observaciones", "textarea", "Seguimiento")
        };

        public static readonly DecimosCampo[] CamposRdep = {
            new DecimosCampo("Fecha", "Fecha", "date", "Registro"),
            new DecimosCampo("Discapacidad", "Discapacidad", "select", "Registro", options: SiNo),
            new DecimosCampo("Sueldos", "Sueldos", "money-input", "Rubros", 0, 19, 6),
            new DecimosCampo("Sobresueldos", "Sobresueldos", "money-input", "Rubros", 0, 19, 6),
            new DecimosCampo("Utilidades", "Utilidades", "money-input", "Rubros", 0, 19, 6),
            new DecimosCampo("DecimoTercero", "Décimo tercero", "money-input", "Rubros", 0, 19, 6),
            new DecimosCampo("DecimoCuarto", "Décimo cuarto", "money-input", "Rubros", 0, 19, 6),
            new DecimosCampo("FondoReserva", "Fondo de reserva", "money-input", "Rubros", 0, 19, 6),
            new DecimosCampo("AporteIessPersonal", "Aporte IESS personal", "money-input", "Rubros", 0, 19, 6),
            new DecimosCampo("GastosPersonales", "Gastos personales", "money-input", "Rubros", 0, 19, 6),
            new DecimosCampo("EnviadoServicioCliente", "Enviado a Servicio al Cliente", "select", "Seguimiento", options: EnvioRdep),
            new DecimosCampo("Observacion", "Observación", "textarea", "Seguimiento")
        };

        private static SqlConnection Conexion()
        {
            return new SqlConnection(ConfigurationManager.ConnectionStrings["DB_9AE444_facturacionAvConnectionString"].ConnectionString);
        }

        public static Dictionary<int, decimal> ObtenerBases(out string error)
        {
            error = null;
            try
            {
                using (var cn = Conexion())
                {
                    cn.Open();
                    return LeerBases(cn, null);
                }
            }
            catch (Exception ex) { error = Error(ex); return new Dictionary<int, decimal>(); }
        }

        private static Dictionary<int, decimal> LeerBases(SqlConnection cn, SqlTransaction tx)
        {
            var bases = new Dictionary<int, decimal>();
            using (var cmd = new SqlCommand("SELECT Anio, Valor FROM dbo.GTDECIMOSBASE", cn, tx))
            using (var rd = cmd.ExecuteReader())
                while (rd.Read()) bases.Add(rd.GetInt32(0), rd.GetDecimal(1));
            return bases;
        }

        public static bool Cargar(int idServicio, out DecimosDocumento doc, out string error)
        {
            doc = new DecimosDocumento(); error = null;
            try
            {
                using (var cn = Conexion())
                {
                    cn.Open();
                    using (var cmd = new SqlCommand(@"SELECT Revision, Anio, RegionCuarto, PatronoComplemento,
                        IdentificacionComplemento, RepresentanteComplemento, IdentificacionRepComplemento,
                        ClaveIessComplemento, ClaveMrlComplemento
                        FROM dbo.GTDECIMOSCABECERA WHERE IdClienteServicio=@Id", cn))
                    {
                        cmd.Parameters.Add("@Id", SqlDbType.Int).Value = idServicio;
                        using (var rd = cmd.ExecuteReader())
                            if (rd.Read())
                            {
                                doc.Revision = rd.GetInt32(0);
                                doc.Anio = rd.IsDBNull(1) ? 0 : rd.GetInt32(1);
                                doc.RegionCuarto = Texto(rd, 2);
                                doc.PatronoComplemento = Texto(rd, 3);
                                doc.IdentificacionComplemento = Texto(rd, 4);
                                doc.RepresentanteComplemento = Texto(rd, 5);
                                doc.IdentificacionRepComplemento = Texto(rd, 6);
                                doc.ClaveIessComplemento = Texto(rd, 7);
                                doc.ClaveMrlComplemento = Texto(rd, 8);
                            }
                    }
                    var porId = new Dictionary<Guid, DecimosTrabajador>();
                    using (var cmd = new SqlCommand(@"SELECT IdTrabajador, Nombres, Apellidos, Identificacion, CodigoOcupacion
                        FROM dbo.GTDECIMOSTRABAJADOR WHERE IdClienteServicio=@Id ORDER BY Apellidos, Nombres, Identificacion", cn))
                    {
                        cmd.Parameters.Add("@Id", SqlDbType.Int).Value = idServicio;
                        using (var rd = cmd.ExecuteReader())
                            while (rd.Read())
                            {
                                Guid id = rd.GetGuid(0);
                                var t = new DecimosTrabajador { Id = id.ToString("D"), Nombres = Texto(rd, 1),
                                    Apellidos = Texto(rd, 2), Identificacion = Texto(rd, 3), CodigoOcupacion = Texto(rd, 4) };
                                doc.Trabajadores.Add(t); porId.Add(id, t);
                            }
                    }
                    LeerDetalle(cn, idServicio, "GTDECIMOSCUARTO", CamposCuarto, porId, (t, d) => t.Cuarto = d);
                    LeerDetalle(cn, idServicio, "GTDECIMOSTERCERO", CamposTercero, porId, (t, d) => t.Tercero = d);
                    LeerDetalle(cn, idServicio, "GTDECIMOSRDEP", CamposRdep, porId, (t, d) => t.Rdep = d);
                }
                return true;
            }
            catch (Exception ex) { doc = null; error = Error(ex); return false; }
        }

        private static string Texto(SqlDataReader rd, int i) { return rd.IsDBNull(i) ? "" : rd.GetString(i); }

        private static void LeerDetalle(SqlConnection cn, int servicio, string tabla, DecimosCampo[] campos,
            Dictionary<Guid, DecimosTrabajador> trabajadores, Action<DecimosTrabajador, Dictionary<string, string>> asignar)
        {
            string columnas = string.Join(",", campos.Select(c => "D.[" + c.Key + "]"));
            string sql = "SELECT D.IdTrabajador," + columnas + " FROM dbo." + tabla +
                " D INNER JOIN dbo.GTDECIMOSTRABAJADOR T ON T.IdTrabajador=D.IdTrabajador WHERE T.IdClienteServicio=@Id";
            using (var cmd = new SqlCommand(sql, cn))
            {
                cmd.Parameters.Add("@Id", SqlDbType.Int).Value = servicio;
                using (var rd = cmd.ExecuteReader())
                    while (rd.Read())
                    {
                        DecimosTrabajador t;
                        if (!trabajadores.TryGetValue(rd.GetGuid(0), out t)) continue;
                        var datos = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                        for (int i = 0; i < campos.Length; i++)
                        {
                            if (rd.IsDBNull(i + 1)) continue;
                            object valor = rd.GetValue(i + 1);
                            datos[campos[i].Key] = campos[i].Type == "select" && campos[i].Options == SiNo
                                ? ((bool)valor ? "SI" : "NO")
                                : campos[i].Type == "date" ? ((DateTime)valor).ToString("yyyy-MM-dd", Inv)
                                : (valor is decimal decVal)
                                    ? ((decVal % 1 == 0) ? ((long)decVal).ToString(Inv) : decVal.ToString("0.##", Inv))
                                    : Convert.ToString(valor, Inv);
                        }
                        asignar(t, datos);
                    }
            }
        }

        public static bool Guardar(int idServicio, int usuario, DecimosDocumento doc, bool finalizar, out string error)
        {
            error = null;
            try
            {
                using (var cn = Conexion())
                {
                    cn.Open();
                    using (var tx = cn.BeginTransaction(IsolationLevel.ReadCommitted))
                    {
                        var bases = LeerBases(cn, tx);
                        ValidarYCalcular(doc, bases, finalizar);
                        int revision = RevisionActual(cn, tx, idServicio);
                        if (revision != doc.Revision)
                            throw new InvalidOperationException("Otro usuario guardó cambios en esta gestión. Recargue antes de continuar.");
                        GuardarCabecera(cn, tx, idServicio, usuario, doc, revision);
                        foreach (string tabla in new[] { "GTDECIMOSCUARTO", "GTDECIMOSTERCERO", "GTDECIMOSRDEP" })
                            Ejecutar(cn, tx, "DELETE D FROM dbo." + tabla + " D INNER JOIN dbo.GTDECIMOSTRABAJADOR T ON T.IdTrabajador=D.IdTrabajador WHERE T.IdClienteServicio=@Id", idServicio);
                        Ejecutar(cn, tx, "DELETE FROM dbo.GTDECIMOSTRABAJADOR WHERE IdClienteServicio=@Id", idServicio);
                        foreach (var t in doc.Trabajadores)
                        {
                            Guid id = Guid.Parse(t.Id);
                            using (var cmd = new SqlCommand(@"INSERT INTO dbo.GTDECIMOSTRABAJADOR
                                (IdTrabajador,IdClienteServicio,Nombres,Apellidos,Identificacion,CodigoOcupacion)
                                VALUES (@Trabajador,@Servicio,@Nombres,@Apellidos,@Identificacion,@Codigo)", cn, tx))
                            {
                                cmd.Parameters.Add("@Trabajador", SqlDbType.UniqueIdentifier).Value = id;
                                cmd.Parameters.Add("@Servicio", SqlDbType.Int).Value = idServicio;
                                cmd.Parameters.Add("@Nombres", SqlDbType.NVarChar, 180).Value = Nulo(t.Nombres);
                                cmd.Parameters.Add("@Apellidos", SqlDbType.NVarChar, 180).Value = Nulo(t.Apellidos);
                                cmd.Parameters.Add("@Identificacion", SqlDbType.NVarChar, 50).Value = Nulo(t.Identificacion);
                                cmd.Parameters.Add("@Codigo", SqlDbType.NVarChar, 50).Value = Nulo(t.CodigoOcupacion);
                                cmd.ExecuteNonQuery();
                            }
                            if (t.Cuarto != null && TieneDatos(t.Cuarto)) GuardarDetalle(cn, tx, "GTDECIMOSCUARTO", CamposCuarto, id, t.Cuarto);
                            if (t.Tercero != null && TieneDatos(t.Tercero)) GuardarDetalle(cn, tx, "GTDECIMOSTERCERO", CamposTercero, id, t.Tercero);
                            if (t.Rdep != null && TieneDatos(t.Rdep)) GuardarDetalle(cn, tx, "GTDECIMOSRDEP", CamposRdep, id, t.Rdep);
                        }
                        Cliente360ActividadService.RegistrarVenta(tx.Connection, tx, idServicio, usuario, "Legalización de décimos guardada"); tx.Commit();
                        doc.Revision = revision + 1;
                    }
                }
                return true;
            }
            catch (Exception ex) { error = Error(ex); return false; }
        }

        private static int RevisionActual(SqlConnection cn, SqlTransaction tx, int servicio)
        {
            using (var cmd = new SqlCommand("SELECT Revision FROM dbo.GTDECIMOSCABECERA WITH (UPDLOCK,HOLDLOCK) WHERE IdClienteServicio=@Id", cn, tx))
            {
                cmd.Parameters.Add("@Id", SqlDbType.Int).Value = servicio;
                object v = cmd.ExecuteScalar();
                return v == null || v == DBNull.Value ? 0 : Convert.ToInt32(v, Inv);
            }
        }

        private static void GuardarCabecera(SqlConnection cn, SqlTransaction tx, int servicio, int usuario, DecimosDocumento d, int revision)
        {
            string sql = revision == 0
                ? @"INSERT INTO dbo.GTDECIMOSCABECERA (IdClienteServicio,Revision,Anio,RegionCuarto,PatronoComplemento,
                    IdentificacionComplemento,RepresentanteComplemento,IdentificacionRepComplemento,
                    ClaveIessComplemento,ClaveMrlComplemento,ActualizadoPor)
                    VALUES (@Id,1,@Anio,@Region,@Patrono,@Identificacion,@Representante,@IdentificacionRep,
                    @ClaveIess,@ClaveMrl,@Usuario)"
                : @"UPDATE dbo.GTDECIMOSCABECERA SET Revision=Revision+1,Anio=@Anio,RegionCuarto=@Region,
                    PatronoComplemento=@Patrono,IdentificacionComplemento=@Identificacion,
                    RepresentanteComplemento=@Representante,IdentificacionRepComplemento=@IdentificacionRep,
                    ClaveIessComplemento=@ClaveIess,ClaveMrlComplemento=@ClaveMrl,
                    ActualizadoPor=@Usuario,ActualizadoEn=SYSUTCDATETIME() WHERE IdClienteServicio=@Id";
            using (var cmd = new SqlCommand(sql, cn, tx))
            {
                cmd.Parameters.Add("@Id", SqlDbType.Int).Value = servicio;
                cmd.Parameters.Add("@Usuario", SqlDbType.Int).Value = usuario;
                cmd.Parameters.Add("@Anio", SqlDbType.Int).Value = d.Anio > 0 ? (object)d.Anio : DBNull.Value;
                cmd.Parameters.Add("@Region", SqlDbType.VarChar, 12).Value = Nulo(d.RegionCuarto);
                cmd.Parameters.Add("@Patrono", SqlDbType.NVarChar, 250).Value = Nulo(d.PatronoComplemento);
                cmd.Parameters.Add("@Identificacion", SqlDbType.NVarChar, 30).Value = Nulo(d.IdentificacionComplemento);
                cmd.Parameters.Add("@Representante", SqlDbType.NVarChar, 250).Value = Nulo(d.RepresentanteComplemento);
                cmd.Parameters.Add("@IdentificacionRep", SqlDbType.NVarChar, 30).Value = Nulo(d.IdentificacionRepComplemento);
                cmd.Parameters.Add("@ClaveIess", SqlDbType.NVarChar, 100).Value = Nulo(d.ClaveIessComplemento);
                cmd.Parameters.Add("@ClaveMrl", SqlDbType.NVarChar, 100).Value = Nulo(d.ClaveMrlComplemento);
                cmd.ExecuteNonQuery();
            }
        }

        private static void Ejecutar(SqlConnection cn, SqlTransaction tx, string sql, int servicio)
        {
            using (var cmd = new SqlCommand(sql, cn, tx))
            { cmd.Parameters.Add("@Id", SqlDbType.Int).Value = servicio; cmd.ExecuteNonQuery(); }
        }

        private static void GuardarDetalle(SqlConnection cn, SqlTransaction tx, string tabla, DecimosCampo[] campos,
            Guid trabajador, Dictionary<string, string> datos)
        {
            string nombres = string.Join(",", campos.Select(c => "[" + c.Key + "]"));
            string parametros = string.Join(",", campos.Select(c => "@" + c.Key));
            using (var cmd = new SqlCommand("INSERT INTO dbo." + tabla + " (IdTrabajador," + nombres + ") VALUES (@Id," + parametros + ")", cn, tx))
            {
                cmd.Parameters.Add("@Id", SqlDbType.UniqueIdentifier).Value = trabajador;
                foreach (var campo in campos)
                {
                    string valor = Valor(datos, campo.Key);
                    SqlParameter p;
                    switch (campo.Type)
                    {
                        case "number": case "money": case "money-input":
                            p = cmd.Parameters.Add("@" + campo.Key, SqlDbType.Decimal);
                            p.Precision = campo.Precision; p.Scale = campo.Scale;
                            p.Value = valor.Length == 0 ? (object)DBNull.Value : Decimal(valor, campo.Label);
                            break;
                        case "date":
                            p = cmd.Parameters.Add("@" + campo.Key, SqlDbType.Date);
                            p.Value = valor.Length == 0 ? (object)DBNull.Value : Fecha(valor, campo.Label);
                            break;
                        case "select" when campo.Options == SiNo:
                            p = cmd.Parameters.Add("@" + campo.Key, SqlDbType.Bit);
                            p.Value = valor.Length == 0 ? (object)DBNull.Value : valor == "SI";
                            break;
                        default:
                            p = cmd.Parameters.Add("@" + campo.Key, SqlDbType.NVarChar, campo.MaxLength > 0 ? campo.MaxLength : -1);
                            p.Value = Nulo(valor);
                            break;
                    }
                }
                cmd.ExecuteNonQuery();
            }
        }

        public static void ValidarYCalcular(DecimosDocumento doc, Dictionary<int, decimal> bases, bool finalizar)
        {
            if (doc == null) throw new InvalidOperationException("El borrador está incompleto.");
            if (doc.Trabajadores == null || doc.Trabajadores.Count > 1000)
                throw new InvalidOperationException("Cantidad de trabajadores inválida.");
            if (doc.Anio != 0 && (doc.Anio < 1900 || doc.Anio > 9999))
                throw new InvalidOperationException("Revise el año del período.");
            if (!string.IsNullOrWhiteSpace(doc.RegionCuarto) && doc.RegionCuarto != "COSTA" && doc.RegionCuarto != "SIERRA")
                throw new InvalidOperationException("Seleccione una región válida.");
            Limite(doc.PatronoComplemento, 250, "Patrono");
            Limite(doc.IdentificacionComplemento, 30, "Identificación del patrono");
            Limite(doc.RepresentanteComplemento, 250, "Representante");
            Limite(doc.IdentificacionRepComplemento, 30, "Identificación del representante");
            if (doc.Anio == 0) doc.Anio = DateTime.Today.Year;
            if (string.IsNullOrWhiteSpace(doc.RegionCuarto)) doc.RegionCuarto = "SIERRA";
            var ids = new HashSet<Guid>();
            var identificaciones = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var t in doc.Trabajadores)
            {
                Guid id;
                if (t == null || !Guid.TryParse(t.Id, out id) || id == Guid.Empty || !ids.Add(id))
                    throw new InvalidOperationException("Revise los identificadores de trabajadores.");
                Limite(t.Nombres, 180, "Nombres del trabajador");
                Limite(t.Apellidos, 180, "Apellidos del trabajador");
                Limite(t.Identificacion, 50, "Identificación del trabajador");
                Limite(t.CodigoOcupacion, 50, "Código de ocupación");
                if (!string.IsNullOrWhiteSpace(t.Identificacion) && !identificaciones.Add(t.Identificacion.Trim()))
                    throw new InvalidOperationException("Un trabajador está repetido en el caso.");
                bool tieneCuarto = t.Cuarto != null && TieneDatos(t.Cuarto);
                bool tieneTercero = t.Tercero != null && TieneDatos(t.Tercero);
                bool tieneRdep = t.Rdep != null && TieneDatos(t.Rdep);
                if (finalizar && !tieneCuarto && !tieneTercero && !tieneRdep)
                    throw new InvalidOperationException("El trabajador " + (t.Nombres ?? "") + " " + (t.Apellidos ?? "") + " no tiene datos registrados en ninguna pestaña.");
                if (finalizar && (string.IsNullOrWhiteSpace(t.Nombres) || string.IsNullOrWhiteSpace(t.Apellidos) || string.IsNullOrWhiteSpace(t.Identificacion)))
                    throw new InvalidOperationException("Complete nombres, apellidos e identificación de cada trabajador antes de finalizar.");
                if (tieneCuarto) ValidarCampos(t.Cuarto, CamposCuarto);
                if (tieneTercero) ValidarCampos(t.Tercero, CamposTercero);
                if (tieneRdep) ValidarCampos(t.Rdep, CamposRdep);
                if (tieneCuarto)
                {
                    decimal baseAnual = 0m;
                    string dias = Valor(t.Cuarto, "Dias"), horas = Valor(t.Cuarto, "Horas");
                    string mensualizadoCuarto = Valor(t.Cuarto, "Mensualizado");
                    if (finalizar && (dias.Length == 0 || horas.Length == 0 || string.IsNullOrWhiteSpace(doc.RegionCuarto)))
                        throw new InvalidOperationException("Complete región, días y horas del Décimo Cuarto antes de finalizar.");
                    if (!bases.TryGetValue(doc.Anio, out baseAnual))
                    {
                        if (bases.ContainsKey(2026)) baseAnual = bases[2026];
                        else if (bases.Count > 0) baseAnual = bases.Values.Last();
                        else baseAnual = 482m;
                    }
                    bool tieneCalculo = dias.Length > 0 && horas.Length > 0 && baseAnual > 0m;
                    decimal calculado = mensualizadoCuarto == "SI" ? 0m : (tieneCalculo
                        ? Math.Round(Decimal(dias, "Días") / 360m * baseAnual * (Decimal(horas, "Horas") / 40m), 2) : 0m);
                    if (calculado >= 10000000000000000m)
                        throw new InvalidOperationException("El valor calculado del Décimo Cuarto excede la capacidad del registro.");
                    t.Cuarto["ValorPagar"] = mensualizadoCuarto == "SI" ? "0.00" : (tieneCalculo
                        ? calculado.ToString("0.00", Inv) : "");
                    if (finalizar && Valor(t.Cuarto, "ValorPagar").Length == 0)
                        throw new InvalidOperationException("No hay base aprobada para calcular el Décimo Cuarto del año elegido.");
                }
                if (tieneTercero)
                {
                    string ganado = Valor(t.Tercero, "GanadoAnio");
                    string mensualizado = Valor(t.Tercero, "Mensualizado");
                    string retencion = Valor(t.Tercero, "ValorPagadoMensualizado");
                    if (finalizar && (ganado.Length == 0 && mensualizado != "SI"))
                        throw new InvalidOperationException("Complete el total ganado en el período o marque mensualizado en Décimo Tercero antes de finalizar.");
                    decimal totGanado = ganado.Length > 0 ? Decimal(ganado, "Total ganado en el período") : 0m;
                    decimal ret = retencion.Length > 0 ? Decimal(retencion, "Retención / anticipos") : 0m;
                    decimal calcTercero = mensualizado == "SI" ? 0m : Math.Max(0m, Math.Round((totGanado / 12m) - ret, 2));
                    t.Tercero["ValorPagar"] = mensualizado == "SI" ? "0.00" : (ganado.Length > 0
                        ? calcTercero.ToString("0.00", Inv) : "");
                }
            }
            if (finalizar && (doc.Anio == 0 || doc.Trabajadores.Count == 0))
                throw new InvalidOperationException("Seleccione el año y registre al menos un trabajador antes de finalizar.");
        }

        private static bool TieneDatos(Dictionary<string, string> d)
        {
            if (d == null || d.Count == 0) return false;
            foreach (var kvp in d)
            {
                if (string.Equals(kvp.Key, "ValorPagar", StringComparison.OrdinalIgnoreCase)) continue;
                if (!string.IsNullOrWhiteSpace(kvp.Value)) return true;
            }
            return false;
        }

        private static void ValidarCampos(Dictionary<string, string> datos, DecimosCampo[] campos)
        {
            if (datos == null) return;
            foreach (var c in campos)
            {
                if (c.ReadOnly) continue; // El servidor sustituye cualquier total enviado por el navegador.
                string v = Valor(datos, c.Key);
                if (v.Length == 0) continue;
                if (c.Type == "number" || c.Type == "money-input")
                {
                    decimal n = Decimal(v, c.Label);
                    decimal maximo = 1m;
                    for (int i = 0; i < c.Precision - c.Scale; i++) maximo *= 10m;
                    if (n < 0 || (c.Precision > 0 && n >= maximo))
                        throw new InvalidOperationException("Valor fuera de rango en " + c.Label + ".");
                    decimal escala = 1m;
                    for (int i = 0; i < c.Scale; i++) escala *= 10m;
                    if (n * escala != decimal.Truncate(n * escala))
                        throw new InvalidOperationException("Demasiados decimales en " + c.Label + ".");
                }
                else if (c.Type == "date") Fecha(v, c.Label);
                else if (c.Type == "select" && (c.Options == null || !c.Options.Contains(v)))
                    throw new InvalidOperationException("Selección inválida en " + c.Label + ".");
                else if (c.MaxLength > 0) Limite(v, c.MaxLength, c.Label);
                else if (v.Length > 4000) throw new InvalidOperationException("Texto demasiado largo en " + c.Label + ".");
            }
        }

        private static decimal Decimal(string valor, string campo)
        {
            if (string.IsNullOrWhiteSpace(valor)) return 0m;
            string s = valor.Trim().Replace("$", "").Replace(" ", "");
            if (s.Contains(".") && s.Contains(","))
            {
                if (s.LastIndexOf(',') > s.LastIndexOf('.'))
                    s = s.Replace(".", "").Replace(",", ".");
                else
                    s = s.Replace(",", "");
            }
            else if (s.Contains(","))
            {
                var parts = s.Split(',');
                if (parts.Length == 2 && parts[1].Length >= 3)
                {
                    s = parts[1].Length == 3
                        ? parts[0] + parts[1]
                        : parts[0] + parts[1].Substring(0, 3) + "." + parts[1].Substring(3);
                }
                else
                {
                    s = s.Replace(",", ".");
                }
            }
            else if (s.Contains("."))
            {
                var parts = s.Split('.');
                if (parts.Length == 2 && parts[1].Length == 3 && decimal.TryParse(parts[0], out var p0) && p0 > 0 && p0 < 100)
                {
                    s = parts[0] + parts[1];
                }
            }
            decimal n;
            if (!decimal.TryParse(s, NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign, Inv, out n))
                throw new InvalidOperationException("Ingrese un número válido en " + campo + ".");
            return n;
        }

        private static DateTime Fecha(string valor, string campo)
        {
            DateTime d;
            if (!DateTime.TryParseExact(valor, "yyyy-MM-dd", Inv, DateTimeStyles.None, out d))
                throw new InvalidOperationException("Ingrese una fecha válida en " + campo + ".");
            return d;
        }

        private static void Limite(string valor, int max, string campo)
        {
            if ((valor ?? "").Length > max) throw new InvalidOperationException("Texto demasiado largo en " + campo + ".");
        }

        private static string Valor(Dictionary<string, string> d, string key)
        {
            string valor;
            return d != null && d.TryGetValue(key, out valor) ? (valor ?? "").Trim() : "";
        }

        private static object Nulo(string valor) { return string.IsNullOrWhiteSpace(valor) ? (object)DBNull.Value : valor.Trim(); }

        private static string Error(Exception ex)
        {
            var sql = ex as SqlException;
            if (sql != null && sql.Number == 208)
                return "Faltan tablas de Legalización Décimos. Ejecute manualmente GestionTributaria/Scripts/CrearLegalizacionDecimos.sql antes de usar esta gestión.";
            var operacion = ex as InvalidOperationException;
            if (operacion != null) return operacion.Message;
            System.Diagnostics.Trace.TraceWarning("Legalización Décimos: " + ex.GetType().Name + " - " + ex.Message);
            return "No fue posible guardar la gestión. El borrador anterior se conserva; revise la conexión o el script SQL.";
        }
    }
}
