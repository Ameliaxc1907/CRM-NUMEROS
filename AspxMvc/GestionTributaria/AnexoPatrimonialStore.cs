using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security;
using System.Text;
using System.Web.Script.Serialization;

namespace AspxMvc.GestionTributaria
{
    public sealed class AnexoPatrimonialRegistro
    {
        public string id { get; set; }
        public string categoria { get; set; }
        public string titulo { get; set; }
        public string resumen { get; set; }
        public decimal valor { get; set; }
        public Dictionary<string, string> campos { get; set; }
    }

    public static class AnexoPatrimonialStore
    {
        private const string NombreConexion = "DB_9AE444_facturacionAvConnectionString";
        private const string NombreTabla = "dbo.GTANEXOPATRIMONIALDETALLE";

        private static JavaScriptSerializer CrearSerializador()
        {
            return new JavaScriptSerializer { MaxJsonLength = int.MaxValue, RecursionLimit = 64 };
        }

        public static IList<AnexoPatrimonialRegistro> LeerPayload(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
                return new List<AnexoPatrimonialRegistro>();

            try
            {
                IList<AnexoPatrimonialRegistro> registros =
                    CrearSerializador().Deserialize<List<AnexoPatrimonialRegistro>>(json)
                    ?? new List<AnexoPatrimonialRegistro>();

                return registros
                    .Where(item => item != null && EsCategoriaValida(item.categoria))
                    .Select(Normalizar)
                    .ToList();
            }
            catch
            {
                return new List<AnexoPatrimonialRegistro>();
            }
        }

        internal static IDictionary<string, int> ContarPorCategoria(string json)
        {
            Dictionary<string, int> conteos = "ABCDEFGHIJ"
                .ToCharArray()
                .ToDictionary(letra => letra.ToString(), letra => 0);

            foreach (AnexoPatrimonialRegistro item in LeerPayload(json))
                conteos[item.categoria]++;

            return conteos;
        }

        public static bool TablaDisponible(out string error)
        {
            error = string.Empty;
            try
            {
                using (SqlConnection conexion = CrearConexion())
                using (SqlCommand comando = new SqlCommand(
                    "select case when object_id(@tabla, 'U') is null then 0 else 1 end", conexion))
                {
                    comando.Parameters.Add("@tabla", SqlDbType.NVarChar, 128).Value = NombreTabla;
                    conexion.Open();
                    return Convert.ToInt32(comando.ExecuteScalar(), CultureInfo.InvariantCulture) == 1;
                }
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }

        public static string Cargar(int idClienteServicio, out string error)
        {
            error = string.Empty;
            if (idClienteServicio <= 0)
                return "[]";
            if (!TablaDisponible(out error))
                return "[]";

            try
            {
                List<string> objetos = new List<string>();
                using (SqlConnection conexion = CrearConexion())
                using (SqlCommand comando = new SqlCommand(
                    "select DatosJson from " + NombreTabla +
                    " where IdClienteServicio = @id and Estado = 'A' order by Orden, IdDetalle", conexion))
                {
                    comando.Parameters.Add("@id", SqlDbType.Int).Value = idClienteServicio;
                    conexion.Open();
                    using (SqlDataReader lector = comando.ExecuteReader())
                    {
                        while (lector.Read())
                        {
                            string json = lector.IsDBNull(0) ? string.Empty : lector.GetString(0);
                            if (!string.IsNullOrWhiteSpace(json))
                                objetos.Add(json);
                        }
                    }
                }
                return "[" + string.Join(",", objetos) + "]";
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return "[]";
            }
        }

        public static bool Guardar(int idClienteServicio, int idUsuario, string json, out string error)
        {
            error = string.Empty;
            if (idClienteServicio <= 0)
            {
                error = "No existe un servicio de cliente al cual asociar el anexo patrimonial.";
                return false;
            }
            if (!TablaDisponible(out error))
            {
                if (string.IsNullOrWhiteSpace(error))
                    error = "Falta ejecutar la migración de GTANEXOPATRIMONIALDETALLE.";
                return false;
            }

            IList<AnexoPatrimonialRegistro> registros = LeerPayload(json);
            JavaScriptSerializer serializer = CrearSerializador();

            try
            {
                using (SqlConnection conexion = CrearConexion())
                {
                    conexion.Open();
                    using (SqlTransaction transaccion = conexion.BeginTransaction())
                    {
                        using (SqlCommand eliminar = new SqlCommand(
                            "delete from " + NombreTabla + " where IdClienteServicio = @id", conexion, transaccion))
                        {
                            eliminar.Parameters.Add("@id", SqlDbType.Int).Value = idClienteServicio;
                            eliminar.ExecuteNonQuery();
                        }

                        int orden = 0;
                        foreach (AnexoPatrimonialRegistro item in registros)
                        {
                            orden++;
                            using (SqlCommand insertar = new SqlCommand(
                                "insert into " + NombreTabla +
                                " (IdClienteServicio, RegistroUid, Categoria, Resumen, Valor, DatosJson, Orden, Estado, FechaRegistro, IdUsuario) " +
                                "values (@servicio, @uid, @categoria, @resumen, @valor, @json, @orden, 'A', getdate(), @usuario)",
                                conexion, transaccion))
                            {
                                insertar.Parameters.Add("@servicio", SqlDbType.Int).Value = idClienteServicio;
                                insertar.Parameters.Add("@uid", SqlDbType.NVarChar, 50).Value = Limitar(item.id, 50);
                                insertar.Parameters.Add("@categoria", SqlDbType.Char, 1).Value = item.categoria;
                                insertar.Parameters.Add("@resumen", SqlDbType.NVarChar, 250).Value = Limitar(item.resumen, 250);
                                SqlParameter valor = insertar.Parameters.Add("@valor", SqlDbType.Decimal);
                                valor.Precision = 18;
                                valor.Scale = 2;
                                valor.Value = item.valor;
                                insertar.Parameters.Add("@json", SqlDbType.NVarChar, -1).Value = serializer.Serialize(item);
                                insertar.Parameters.Add("@orden", SqlDbType.Int).Value = orden;
                                insertar.Parameters.Add("@usuario", SqlDbType.Int).Value = idUsuario;
                                insertar.ExecuteNonQuery();
                            }
                        }

                        Cliente360ActividadService.RegistrarVenta(transaccion.Connection, transaccion, idClienteServicio, idUsuario, "Anexo patrimonial guardado"); transaccion.Commit();
                    }
                }
                return true;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }

        public static bool ActualizarValoresRegistros(int idClienteServicio, int idUsuario, Dictionary<string, decimal> valoresPorUid)
        {
            if (idClienteServicio <= 0 || valoresPorUid == null || valoresPorUid.Count == 0)
                return false;

            string error;
            string json = Cargar(idClienteServicio, out error);
            IList<AnexoPatrimonialRegistro> registros = LeerPayload(json);

            bool modificado = false;
            foreach (var kvp in valoresPorUid)
            {
                string uid = kvp.Key;
                decimal nuevoValor = kvp.Value;

                var reg = registros.FirstOrDefault(r => string.Equals(r.id, uid, StringComparison.OrdinalIgnoreCase));
                if (reg != null)
                {
                    if (reg.valor != nuevoValor)
                    {
                        reg.valor = nuevoValor;
                        reg.campos = reg.campos ?? new Dictionary<string, string>();
                        if (reg.campos.ContainsKey("valor")) reg.campos["valor"] = nuevoValor.ToString("F2", CultureInfo.InvariantCulture);
                        if (reg.campos.ContainsKey("avaluo")) reg.campos["avaluo"] = nuevoValor.ToString("F2", CultureInfo.InvariantCulture);
                        if (reg.campos.ContainsKey("saldo")) reg.campos["saldo"] = nuevoValor.ToString("F2", CultureInfo.InvariantCulture);
                        modificado = true;
                    }
                }
            }

            if (modificado)
            {
                JavaScriptSerializer serializer = CrearSerializador();
                string jsonActualizado = serializer.Serialize(registros);
                return Guardar(idClienteServicio, idUsuario, jsonActualizado, out error);
            }

            return true;
        }

        private static SqlConnection CrearConexion()
        {
            ConnectionStringSettings configuracion = ConfigurationManager.ConnectionStrings[NombreConexion];
            if (configuracion == null || string.IsNullOrWhiteSpace(configuracion.ConnectionString))
                throw new InvalidOperationException("No se encontró la cadena de conexión " + NombreConexion + ".");
            return new SqlConnection(configuracion.ConnectionString);
        }

        private static bool EsCategoriaValida(string categoria)
        {
            return !string.IsNullOrWhiteSpace(categoria)
                && categoria.Length == 1
                && "ABCDEFGHIJ".Contains(categoria.ToUpperInvariant());
        }

        private static AnexoPatrimonialRegistro Normalizar(AnexoPatrimonialRegistro item)
        {
            item.id = string.IsNullOrWhiteSpace(item.id) ? Guid.NewGuid().ToString("N") : Limitar(item.id, 50);
            item.categoria = item.categoria.ToUpperInvariant();
            item.titulo = Limitar(item.titulo, 120);
            item.resumen = Limitar(item.resumen, 250);
            item.campos = item.campos ?? new Dictionary<string, string>();

            if (item.valor <= 0)
            {
                string[] keys = new[] { "saldo", "valor", "patrimonioAnterior" };
                foreach (var k in keys)
                {
                    if (item.campos.ContainsKey(k) && !string.IsNullOrWhiteSpace(item.campos[k]))
                    {
                        decimal val;
                        if (decimal.TryParse(item.campos[k].Replace(",", "."), NumberStyles.Any, CultureInfo.InvariantCulture, out val) && val > 0)
                        {
                            item.valor = val;
                            break;
                        }
                    }
                }
            }

            return item;
        }

        private static string Limitar(string texto, int longitud)
        {
            texto = texto ?? string.Empty;
            return texto.Length <= longitud ? texto : texto.Substring(0, longitud);
        }

        public static string GenerarXmlDecPat(int idClienteServicio, out string error)
        {
            error = string.Empty;
            string json = Cargar(idClienteServicio, out error);
            if (!string.IsNullOrWhiteSpace(error) || string.IsNullOrWhiteSpace(json) || json == "[]")
            {
                if (string.IsNullOrWhiteSpace(error)) error = "No existen registros patrimoniales asociados a este servicio.";
                return string.Empty;
            }

            string numIdent = string.Empty;
            string nombreCliente = string.Empty;
            string tipoIdent = string.Empty;
            string anioServicio = string.Empty;

            try
            {
                using (var db = new Datos.DB_9AE444_facturacionAvEntities())
                {
                    var cs = db.GTCLIENTESSERVICIOS.FirstOrDefault(c => c.sec == idClienteServicio);
                    if (cs != null)
                    {
                        if (!string.IsNullOrWhiteSpace(cs.anio))
                            anioServicio = cs.anio.Trim();

                        if (cs.idCliente.HasValue)
                        {
                            var cli = db.CLIENTES.FirstOrDefault(c => c.codCliente == cs.idCliente.Value);
                            if (cli != null)
                            {
                                numIdent = (cli.numeroIdentificacion ?? string.Empty).Trim();
                                nombreCliente = (cli.nombreRazonSocial ?? string.Empty).Trim();
                                tipoIdent = (cli.tipoIdentificacion ?? string.Empty).Trim();
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                error = "Error al consultar los datos del cliente/servicio: " + ex.Message;
                return string.Empty;
            }

            return GenerarXmlDecPatDesdeJson(json, numIdent, nombreCliente, tipoIdent, anioServicio, out error);
        }

        public static string GenerarXmlDecPatDesdeJson(string json, out string error)
        {
            return GenerarXmlDecPatDesdeJson(json, null, null, null, null, out error);
        }

        public static string GenerarXmlDecPatDesdeJson(string json, string clienteNumIdent, string clienteNombre, string clienteTipoIdent, string servicioAnio, out string error)
        {
            error = string.Empty;
            IList<AnexoPatrimonialRegistro> registros = LeerPayload(json);
            if (registros == null || registros.Count == 0)
            {
                error = "El anexo no contiene registros patrimoniales.";
                return string.Empty;
            }

            AnexoPatrimonialRegistro recJ = registros.FirstOrDefault(item => item.categoria == "J");
            Dictionary<string, string> jCampos = (recJ != null && recJ.campos != null) ? recJ.campos : new Dictionary<string, string>();

            // 1. Año fiscal: prioridad al año del servicio, luego jCampos, luego año actual
            string anio = !string.IsNullOrWhiteSpace(servicioAnio) ? servicioAnio.Trim() : (jCampos.ContainsKey("xmlAnio") && !string.IsNullOrWhiteSpace(jCampos["xmlAnio"]) ? jCampos["xmlAnio"].Trim() : DateTime.Now.Year.ToString(CultureInfo.InvariantCulture));

            // 2. Número de identificación: prioridad a datos del cliente
            string numIdent = !string.IsNullOrWhiteSpace(clienteNumIdent) ? clienteNumIdent.Trim() : (jCampos.ContainsKey("xmlNumIdent") ? jCampos["xmlNumIdent"].Trim() : string.Empty);
            numIdent = SanitizarNumIdent(numIdent);

            // 3. Nombre / Razón social: prioridad a datos del cliente
            string rawNombre = !string.IsNullOrWhiteSpace(clienteNombre) ? clienteNombre.Trim() : (jCampos.ContainsKey("xmlNombre") ? jCampos["xmlNombre"].Trim() : string.Empty);
            string nombre = SanitizarNombreXml(rawNombre);

            if (string.IsNullOrWhiteSpace(numIdent) || string.IsNullOrWhiteSpace(nombre))
            {
                error = "No se puede generar el XML de la Declaración Patrimonial: falta el número de identificación o el nombre/razón social del contribuyente.";
                return string.Empty;
            }

            // 4. Tipo de identificación
            string rawTipoIdent = !string.IsNullOrWhiteSpace(clienteTipoIdent) ? clienteTipoIdent : (jCampos.ContainsKey("xmlTipoIdent") ? jCampos["xmlTipoIdent"] : string.Empty);
            string tipoIdent = DeterminarTipoIdent(rawTipoIdent, numIdent);

            // 5. Tipo de declaración (IND, SOC, SCD)
            string rawTipoDec = jCampos.ContainsKey("xmlTipoDec") && !string.IsNullOrWhiteSpace(jCampos["xmlTipoDec"]) ? jCampos["xmlTipoDec"].Trim().ToUpperInvariant() : "IND";
            string tipoDec = "IND";
            if (rawTipoDec == "SOC" || rawTipoDec == "CON") tipoDec = "SOC";
            else if (rawTipoDec == "SCD") tipoDec = "SCD";

            // 6. Cónyuge (directo en decPat, solo si SOC o posee cónyuge)
            string poseeConyuge = jCampos.ContainsKey("xmlPoseeConyuge") && !string.IsNullOrWhiteSpace(jCampos["xmlPoseeConyuge"]) ? jCampos["xmlPoseeConyuge"].Trim().ToUpperInvariant() : (tipoDec == "SOC" ? "SI" : "NO");
            string numIdentConyuge = SanitizarNumIdent(jCampos.ContainsKey("xmlNumIdentConyuge") ? jCampos["xmlNumIdentConyuge"] : string.Empty);
            string nombreConyuge = SanitizarNombreXml(jCampos.ContainsKey("xmlNombreConyuge") ? jCampos["xmlNombreConyuge"] : string.Empty);
            string rawTipoIdentConyuge = jCampos.ContainsKey("xmlTipoIdentConyuge") ? jCampos["xmlTipoIdentConyuge"] : string.Empty;
            string tipoIdentConyuge = DeterminarTipoIdent(rawTipoIdentConyuge, numIdentConyuge);

            bool emitirConyuge = (tipoDec == "SOC" || poseeConyuge == "SI") && !string.IsNullOrWhiteSpace(numIdentConyuge) && !string.IsNullOrWhiteSpace(nombreConyuge);

            // 7. Regularización activos (vigente EXCLUSIVAMENTE para la declaración del año fiscal 2021)
            bool aplicaRegularizacion = (anio == "2021");
            string regularizacion = jCampos.ContainsKey("xmlRegularizacion") && !string.IsNullOrWhiteSpace(jCampos["xmlRegularizacion"]) ? jCampos["xmlRegularizacion"].Trim() : "2";
            if (regularizacion != "1" && regularizacion != "2") regularizacion = "2";

            // 8. Totales y Patrimonio
            decimal sumActivos = registros.Where(r => "ABCDEFGH".Contains(r.categoria)).Sum(r => r.valor);
            decimal sumPasivos = registros.Where(r => r.categoria == "I").Sum(r => r.valor);
            decimal sumPatrimonio = sumActivos - sumPasivos;

            decimal totalCreditos = registros.Where(r => r.categoria == "C").Sum(r => r.valor);
            decimal totalDerechos = registros.Where(r => r.categoria == "F").Sum(r => r.valor);

            decimal valHijos = ObtenerDecimal(jCampos, "atribuibleHijos", 0m);
            decimal valConyugal = ObtenerDecimal(jCampos, "sociedadConyugal", 0m);
            decimal valIndividual = ObtenerDecimal(jCampos, "individual", sumPatrimonio);
            if (valHijos + valConyugal == 0m || (valIndividual + valConyugal + valHijos != sumPatrimonio))
            {
                valIndividual = sumPatrimonio - valConyugal - valHijos;
            }

            decimal valAnterior = ObtenerDecimal(jCampos, "anioAnterior", 0m);
            if (valAnterior == 0m && recJ != null && recJ.valor > 0m)
            {
                valAnterior = recJ.valor;
            }

            decimal crecimiento = sumPatrimonio > valAnterior ? (sumPatrimonio - valAnterior) : 0m;
            decimal decrecimiento = sumPatrimonio < valAnterior ? (valAnterior - sumPatrimonio) : 0m;
            string justificRaw = jCampos.ContainsKey("justificVariacion") ? jCampos["justificVariacion"] : (jCampos.ContainsKey("justificacion") ? jCampos["justificacion"] : string.Empty);
            string codJustific = MapearCodigoJustificacion(justificRaw);

            StringBuilder sb = new StringBuilder();
            sb.AppendLine("<?xml version=\"1.0\" encoding=\"UTF-8\"?>");
            sb.AppendLine("<decPat>");
            sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "  <anio>{0}</anio>", Esc(anio)));
            sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "  <tipoDec>{0}</tipoDec>", Esc(tipoDec)));
            sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "  <tipoIdent>{0}</tipoIdent>", Esc(tipoIdent)));
            sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "  <numIdent>{0}</numIdent>", Esc(numIdent)));
            sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "  <nombre>{0}</nombre>", Esc(nombre)));

            if (emitirConyuge)
            {
                sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "  <tipoIdentCony>{0}</tipoIdentCony>", Esc(tipoIdentConyuge)));
                sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "  <numIdentCony>{0}</numIdentCony>", Esc(numIdentConyuge)));
                sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "  <nombreCony>{0}</nombreCony>", Esc(nombreConyuge)));
            }

            if (aplicaRegularizacion)
                sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "  <regularizacionActivos>{0}</regularizacionActivos>", Esc(regularizacion)));
            sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "  <totalCreditos>{0:0.00}</totalCreditos>", totalCreditos));
            sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "  <totalDerechos>{0:0.00}</totalDerechos>", totalDerechos));

            sb.AppendLine("  <patrimonio>");
            sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "    <totalDeclarado>{0:0.00}</totalDeclarado>", sumPatrimonio));
            sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "    <atribuibleHijos>{0:0.00}</atribuibleHijos>", valHijos));
            sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "    <sociedadConyugal>{0:0.00}</sociedadConyugal>", valConyugal));
            sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "    <individual>{0:0.00}</individual>", valIndividual));
            sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "    <anioAnterior>{0:0.00}</anioAnterior>", valAnterior));
            if (crecimiento > 0m)
            {
                sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "    <crecimientoPat>{0:0.00}</crecimientoPat>", crecimiento));
            }
            else if (decrecimiento > 0m)
            {
                sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "    <decrecimientoPat>{0:0.00}</decrecimientoPat>", decrecimiento));
            }
            else
            {
                sb.AppendLine("    <crecimientoPat>0.00</crecimientoPat>");
            }

            if ((crecimiento > 0m || decrecimiento > 0m) && !string.IsNullOrWhiteSpace(codJustific))
            {
                sb.AppendLine("    <justificacion>");
                sb.AppendLine("      <detalleJustificacion>");
                sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "        <justificVariacion>{0}</justificVariacion>", Esc(codJustific)));
                sb.AppendLine("      </detalleJustificacion>");
                sb.AppendLine("    </justificacion>");
            }
            sb.AppendLine("  </patrimonio>");

            // Categoría A: Dinero
            var catA = registros.Where(r => r.categoria == "A").ToList();
            if (catA.Count > 0)
            {
                sb.AppendLine("  <dinero>");
                foreach (var it in catA)
                {
                    var c = it.campos ?? new Dictionary<string, string>();
                    string tipoIngreso = c.ContainsKey("tipoIngreso") ? c["tipoIngreso"] : string.Empty;
                    string dineroEn = (tipoIngreso.IndexOf("Instituciones", StringComparison.OrdinalIgnoreCase) >= 0 || tipoIngreso.StartsWith("IFI", StringComparison.OrdinalIgnoreCase)) ? "IFI" : ((tipoIngreso.IndexOf("depositarios", StringComparison.OrdinalIgnoreCase) >= 0 || tipoIngreso.StartsWith("OTR", StringComparison.OrdinalIgnoreCase)) ? "OTR" : "EFE");
                    string tipo = c.ContainsKey("tipo") ? c["tipo"].ToUpperInvariant() : string.Empty;
                    string tipoInv = tipo.Contains("INVERSION") ? "2" : (tipo.Contains("AHORRO") ? "3" : (tipo.Contains("CORRIENTE") ? "4" : (tipo.Contains("OTRO") ? "5" : "1")));
                    string ubicacionVal = c.ContainsKey("ubicacion") ? c["ubicacion"] : string.Empty;
                    string ubicacion = (ubicacionVal.IndexOf("Exterior", StringComparison.OrdinalIgnoreCase) >= 0 || ubicacionVal.StartsWith("EXT", StringComparison.OrdinalIgnoreCase)) ? "EXT" : "ECU";
                    string pais = CodPais(c.ContainsKey("pais") ? c["pais"] : "Ecuador");
                    sb.AppendLine("    <detalleDinero>");
                    sb.AppendLine("      <dineroEn>" + dineroEn + "</dineroEn>");
                    sb.AppendLine("      <tipoInversion>" + tipoInv + "</tipoInversion>");
                    sb.AppendLine("      <ubicacion>" + ubicacion + "</ubicacion>");
                    sb.AppendLine("      <pais>" + pais + "</pais>");
                    if (dineroEn == "IFI" && ubicacion == "ECU")
                    {
                        string inst = c.ContainsKey("nombreInstitucion") ? c["nombreInstitucion"] : "1134";
                        sb.AppendLine("      <ifiEcuador>" + Esc(ObtenerCodIfi(inst)) + "</ifiEcuador>");
                    }
                    else if ((dineroEn == "IFI" && ubicacion == "EXT") || dineroEn == "OTR")
                    {
                        string instExt = c.ContainsKey("nombreInstitucion") ? c["nombreInstitucion"] : (c.ContainsKey("institucion") ? c["institucion"] : "DEPOSITARIO");
                        sb.AppendLine("      <nombreIfiExterior>" + Esc(SanitizarNombreEntidad(instExt, "DEPOSITARIO")) + "</nombreIfiExterior>");
                    }
                    string moneda = c.ContainsKey("moneda") && c["moneda"] == "USD" ? "DOLAR" : (c.ContainsKey("moneda") ? c["moneda"] : "DOLAR");
                    sb.AppendLine("      <tipoMoneda>" + Esc(SanitizarMoneda(moneda)) + "</tipoMoneda>");
                    sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "      <saldo>{0:0.00}</saldo>", it.valor));
                    sb.AppendLine("      <partesRelacionadas>" + Rel(c.ContainsKey("parteRelacionada") ? c["parteRelacionada"] : "No") + "</partesRelacionadas>");
                    if (aplicaRegularizacion)
                        sb.AppendLine("      <regularizacionActivos>2</regularizacionActivos>");
                    sb.AppendLine("    </detalleDinero>");
                }
                sb.AppendLine("  </dinero>");
            }

            // Categoría B: Inversiones
            var catB = registros.Where(r => r.categoria == "B").ToList();
            if (catB.Count > 0)
            {
                sb.AppendLine("  <inversiones>");
                foreach (var it in catB)
                {
                    var c = it.campos ?? new Dictionary<string, string>();
                    string tipoInvStr = c.ContainsKey("tipoInversion") ? c["tipoInversion"] : string.Empty;
                    string tipoInv = "2";
                    if (tipoInvStr.IndexOf("Fondos de inversión", StringComparison.OrdinalIgnoreCase) >= 0 || tipoInvStr.IndexOf("Fondos de inversion", StringComparison.OrdinalIgnoreCase) >= 0) tipoInv = "5";
                    else if (tipoInvStr.IndexOf("Fideicomiso", StringComparison.OrdinalIgnoreCase) >= 0) tipoInv = "6";
                    else if (tipoInvStr.IndexOf("complementario", StringComparison.OrdinalIgnoreCase) >= 0 || tipoInvStr.IndexOf("previsional", StringComparison.OrdinalIgnoreCase) >= 0) tipoInv = "7";
                    else if (tipoInvStr.IndexOf("sin fines", StringComparison.OrdinalIgnoreCase) >= 0) tipoInv = "8";
                    else tipoInv = "2";

                    string ubicacionVal = c.ContainsKey("ubicacion") ? c["ubicacion"] : string.Empty;
                    string ubicacion = (ubicacionVal.IndexOf("Exterior", StringComparison.OrdinalIgnoreCase) >= 0 || ubicacionVal.StartsWith("EXT", StringComparison.OrdinalIgnoreCase)) ? "EXT" : "ECU";
                    string pais = CodPais(c.ContainsKey("pais") ? c["pais"] : "Ecuador");
                    string rawNombreE = c.ContainsKey("nombreEntidad") ? c["nombreEntidad"] : (it.titulo ?? "EMPRESA");
                    string nombreE = SanitizarNombreEntidad(rawNombreE, "EMPRESA");

                    sb.AppendLine("    <detalleInversiones>");
                    sb.AppendLine("      <tipoInversion>" + tipoInv + "</tipoInversion>");
                    sb.AppendLine("      <ubicacion>" + ubicacion + "</ubicacion>");
                    sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "      <valor>{0:0.00}</valor>", it.valor));
                    sb.AppendLine("      <codpais>" + pais + "</codpais>");
                    sb.AppendLine("      <nombempresa>" + Esc(nombreE) + "</nombempresa>");
                    if (c.ContainsKey("porcentaje") && !string.IsNullOrWhiteSpace(c["porcentaje"]))
                    {
                        decimal pct;
                        if (decimal.TryParse(c["porcentaje"].Replace(",", "."), NumberStyles.Any, CultureInfo.InvariantCulture, out pct) && pct > 0m)
                            sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "      <porcentpart>{0:0.000000}</porcentpart>", pct));
                    }
                    if (c.ContainsKey("numeroAcciones") && !string.IsNullOrWhiteSpace(c["numeroAcciones"]))
                    {
                        string numAccLimpio = SanitizarSoloDigitos(c["numeroAcciones"]);
                        if (!string.IsNullOrWhiteSpace(numAccLimpio) && numAccLimpio != "0")
                            sb.AppendLine("      <numAcc>" + Esc(numAccLimpio) + "</numAcc>");
                    }
                    sb.AppendLine("      <relacionadas>" + Rel(c.ContainsKey("parteRelacionada") ? c["parteRelacionada"] : "No") + "</relacionadas>");
                    if (aplicaRegularizacion)
                        sb.AppendLine("      <regularizacionActivos>2</regularizacionActivos>");
                    sb.AppendLine("    </detalleInversiones>");
                }
                sb.AppendLine("  </inversiones>");
            }

            // Categoría C: Cuentas por Cobrar (sequence en decPat: después de inversiones, antes de vehiculos)
            var catC = registros.Where(r => r.categoria == "C").ToList();
            if (catC.Count > 0)
            {
                sb.AppendLine("  <ctasXCobrar>");
                foreach (var it in catC)
                {
                    var c = it.campos ?? new Dictionary<string, string>();
                    string rawDeudor = c.ContainsKey("nombreDeudor") ? c["nombreDeudor"] : (c.ContainsKey("deudor") ? c["deudor"] : (it.titulo ?? "DEUDOR"));
                    string nombreDeudor = SanitizarNombreEntidad(rawDeudor, "DEUDOR");
                    string identDeudor = SanitizarNumIdent(c.ContainsKey("identificacion") ? c["identificacion"] : (c.ContainsKey("numeroIdentificacion") ? c["numeroIdentificacion"] : string.Empty));
                    string tipoIdDeudor = DeterminarTipoIdent(c.ContainsKey("tipoIdentificacion") ? c["tipoIdentificacion"] : string.Empty, identDeudor);
                    string tipoDeudor = (identDeudor.Length == 13 || (c.ContainsKey("tipoDeudor") && c["tipoDeudor"].IndexOf("JURID", StringComparison.OrdinalIgnoreCase) >= 0)) ? "2" : "1";
                    string ubicacionVal = c.ContainsKey("ubicacion") ? c["ubicacion"] : string.Empty;
                    string ubicacion = (ubicacionVal.IndexOf("Exterior", StringComparison.OrdinalIgnoreCase) >= 0 || ubicacionVal.StartsWith("EXT", StringComparison.OrdinalIgnoreCase)) ? "EXT" : "ECU";
                    string pais = CodPais(c.ContainsKey("pais") ? c["pais"] : "Ecuador");

                    sb.AppendLine("    <detalleCtasXCobrar>");
                    sb.AppendLine("      <nombreDeudor>" + Esc(nombreDeudor) + "</nombreDeudor>");
                    sb.AppendLine("      <tipoDeudor>" + tipoDeudor + "</tipoDeudor>");
                    sb.AppendLine("      <tipoIdentificacion>" + tipoIdDeudor + "</tipoIdentificacion>");
                    if (!string.IsNullOrWhiteSpace(identDeudor) && identDeudor.Length >= 3)
                        sb.AppendLine("      <numeroIdentificacion>" + Esc(identDeudor) + "</numeroIdentificacion>");
                    sb.AppendLine("      <ubicacion>" + ubicacion + "</ubicacion>");
                    sb.AppendLine("      <pais>" + pais + "</pais>");
                    sb.AppendLine("      <partesRelacionadas>" + Rel(c.ContainsKey("parteRelacionada") ? c["parteRelacionada"] : "No") + "</partesRelacionadas>");
                    sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "      <saldo>{0:0.00}</saldo>", it.valor));
                    if (aplicaRegularizacion)
                        sb.AppendLine("      <regularizacionActivos>2</regularizacionActivos>");
                    sb.AppendLine("    </detalleCtasXCobrar>");
                }
                sb.AppendLine("  </ctasXCobrar>");
            }

            // Categoría E: Vehículos (sequence en decPat: antes de otrosBienes)
            var catE = registros.Where(r => r.categoria == "E").ToList();
            if (catE.Count > 0)
            {
                sb.AppendLine("  <vehiculos>");
                foreach (var it in catE)
                {
                    var c = it.campos ?? new Dictionary<string, string>();
                    string tipoVStr = c.ContainsKey("tipoVehiculo") ? c["tipoVehiculo"] : string.Empty;
                    string tipoV = tipoVStr.IndexOf("Nave", StringComparison.OrdinalIgnoreCase) >= 0 ? "2" : (tipoVStr.IndexOf("Aeronave", StringComparison.OrdinalIgnoreCase) >= 0 ? "3" : "1");
                    string ubicacionVal = c.ContainsKey("ubicacion") ? c["ubicacion"] : string.Empty;
                    string ubicacion = (ubicacionVal.IndexOf("Exterior", StringComparison.OrdinalIgnoreCase) >= 0 || ubicacionVal.StartsWith("EXT", StringComparison.OrdinalIgnoreCase)) ? "EXT" : "ECU";
                    string pais = CodPais(c.ContainsKey("pais") ? c["pais"] : "Ecuador");
                    string rawPlaca = c.ContainsKey("registro") && !string.IsNullOrWhiteSpace(c["registro"]) ? c["registro"] : (c.ContainsKey("placa") ? c["placa"] : "SINPLACA");
                    string placa = SanitizarPlaca(rawPlaca);
                    decimal valVehiculo = it.valor > 0m ? it.valor : 0.01m;

                    sb.AppendLine("    <detalleVehiculos>");
                    sb.AppendLine("      <tipoVehiculo>" + tipoV + "</tipoVehiculo>");
                    sb.AppendLine("      <placa>" + Esc(placa) + "</placa>");
                    sb.AppendLine("      <ubicacion>" + ubicacion + "</ubicacion>");
                    sb.AppendLine("      <pais>" + pais + "</pais>");
                    sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "      <valor>{0:0.00}</valor>", valVehiculo));
                    if (aplicaRegularizacion)
                        sb.AppendLine("      <regularizacionActivos>2</regularizacionActivos>");
                    sb.AppendLine("    </detalleVehiculos>");
                }
                sb.AppendLine("  </vehiculos>");
            }

            // Categoría D: Otros Bienes (sequence en decPat: después de vehiculos, antes de bienesInmuebles)
            var catD = registros.Where(r => r.categoria == "D").ToList();
            if (catD.Count > 0)
            {
                sb.AppendLine("  <otrosBienes>");
                foreach (var it in catD)
                {
                    var c = it.campos ?? new Dictionary<string, string>();
                    string tipoBStr = c.ContainsKey("tipoBien") ? c["tipoBien"] : string.Empty;
                    string tipoB = tipoBStr.IndexOf("Inventario", StringComparison.OrdinalIgnoreCase) >= 0 ? "2" : (tipoBStr.IndexOf("biológico", StringComparison.OrdinalIgnoreCase) >= 0 || tipoBStr.IndexOf("biologico", StringComparison.OrdinalIgnoreCase) >= 0 ? "3" : (tipoBStr.IndexOf("Muebles", StringComparison.OrdinalIgnoreCase) >= 0 ? "4" : (tipoBStr.IndexOf("productoras", StringComparison.OrdinalIgnoreCase) >= 0 ? "5" : (tipoBStr.IndexOf("curso", StringComparison.OrdinalIgnoreCase) >= 0 ? "6" : "1"))));
                    string ubicacionVal = c.ContainsKey("ubicacion") ? c["ubicacion"] : string.Empty;
                    string ubicacion = (ubicacionVal.IndexOf("Exterior", StringComparison.OrdinalIgnoreCase) >= 0 || ubicacionVal.StartsWith("EXT", StringComparison.OrdinalIgnoreCase)) ? "EXT" : "ECU";
                    string pais = CodPais(c.ContainsKey("pais") ? c["pais"] : "Ecuador");

                    sb.AppendLine("    <detalleOtrosBienes>");
                    sb.AppendLine("      <tipoBien>" + tipoB + "</tipoBien>");
                    sb.AppendLine("      <ubicacion>" + ubicacion + "</ubicacion>");
                    sb.AppendLine("      <pais>" + pais + "</pais>");
                    // decPat.xsd strictly requires <valor>, not <valorTotal>
                    sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "      <valor>{0:0.00}</valor>", it.valor));
                    if (aplicaRegularizacion)
                        sb.AppendLine("      <regularizacionActivos>2</regularizacionActivos>");
                    sb.AppendLine("    </detalleOtrosBienes>");
                }
                sb.AppendLine("  </otrosBienes>");
            }

            // Categoría G: Bienes Inmuebles
            var catG = registros.Where(r => r.categoria == "G").ToList();
            if (catG.Count > 0)
            {
                sb.AppendLine("  <bienesInmuebles>");
                foreach (var it in catG)
                {
                    var c = it.campos ?? new Dictionary<string, string>();
                    string tipoIStr = c.ContainsKey("tipoInmueble") ? c["tipoInmueble"] : string.Empty;
                    string tipoI = "1";
                    if (tipoIStr.IndexOf("Departamento", StringComparison.OrdinalIgnoreCase) >= 0) tipoI = "2";
                    else if (tipoIStr.IndexOf("Terreno", StringComparison.OrdinalIgnoreCase) >= 0) tipoI = "3";
                    else if (tipoIStr.IndexOf("Oficina", StringComparison.OrdinalIgnoreCase) >= 0) tipoI = "4";
                    else if (tipoIStr.IndexOf("comercial", StringComparison.OrdinalIgnoreCase) >= 0) tipoI = "5";
                    else if (tipoIStr.IndexOf("bodega", StringComparison.OrdinalIgnoreCase) >= 0 || tipoIStr.IndexOf("Almacenera", StringComparison.OrdinalIgnoreCase) >= 0) tipoI = "6";
                    else if (tipoIStr.IndexOf("rural", StringComparison.OrdinalIgnoreCase) >= 0) tipoI = "7";
                    else if (tipoIStr.IndexOf("Otro", StringComparison.OrdinalIgnoreCase) >= 0) tipoI = "9";

                    string ubicacionVal = c.ContainsKey("ubicacion") ? c["ubicacion"] : string.Empty;
                    string ubicacion = (ubicacionVal.IndexOf("Exterior", StringComparison.OrdinalIgnoreCase) >= 0 || ubicacionVal.StartsWith("EXT", StringComparison.OrdinalIgnoreCase)) ? "EXT" : "ECU";
                    string pais = CodPais(c.ContainsKey("pais") ? c["pais"] : "Ecuador");
                    string fechaInsc = c.ContainsKey("fechaInscripcion") && !string.IsNullOrWhiteSpace(c["fechaInscripcion"]) ? c["fechaInscripcion"].Trim() : "01/01/" + anio;
                    if (fechaInsc.Contains("-"))
                    {
                        var parts = fechaInsc.Split('-');
                        if (parts.Length == 3) fechaInsc = parts[2] + "/" + parts[1] + "/" + parts[0];
                    }
                    string claveCat = c.ContainsKey("claveCatastral") && !string.IsNullOrWhiteSpace(c["claveCatastral"]) ? c["claveCatastral"].Trim() : "S/C";
                    if (claveCat.Length > 35) claveCat = claveCat.Substring(0, 35);

                    string codProv = CodProvincia(c.ContainsKey("provincia") ? c["provincia"] : string.Empty);
                    string codCant = CodCanton(c.ContainsKey("canton") ? c["canton"] : string.Empty, codProv);

                    sb.AppendLine("    <detalleBienesInmuebles>");
                    sb.AppendLine("      <tipoInmueble>" + tipoI + "</tipoInmueble>");
                    sb.AppendLine("      <ubicacion>" + ubicacion + "</ubicacion>");
                    sb.AppendLine("      <codPais>" + pais + "</codPais>");
                    if (ubicacion == "ECU")
                    {
                        sb.AppendLine("      <provincia>" + codProv + "</provincia>");
                        sb.AppendLine("      <canton>" + codCant + "</canton>");
                    }
                    sb.AppendLine("      <fechaInscripcion>" + Esc(fechaInsc) + "</fechaInscripcion>");
                    sb.AppendLine("      <claveCat>" + Esc(claveCat) + "</claveCat>");
                    sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "      <valor>{0:0.00}</valor>", it.valor));
                    if (aplicaRegularizacion)
                        sb.AppendLine("      <regularizacionActivos>2</regularizacionActivos>");
                    sb.AppendLine("    </detalleBienesInmuebles>");
                }
                sb.AppendLine("  </bienesInmuebles>");
            }

            // Categoría I: Pasivos
            var catI = registros.Where(r => r.categoria == "I").ToList();
            if (catI.Count > 0)
            {
                sb.AppendLine("  <pasivo>");
                foreach (var it in catI)
                {
                    var c = it.campos ?? new Dictionary<string, string>();
                    string tipoAcreedor = c.ContainsKey("tipoAcreedor") ? c["tipoAcreedor"] : string.Empty;
                    string tipoA = "CRE";
                    if (tipoAcreedor.IndexOf("IFI", StringComparison.OrdinalIgnoreCase) >= 0 || tipoAcreedor.IndexOf("financiera", StringComparison.OrdinalIgnoreCase) >= 0) tipoA = "IFI";
                    else if (tipoAcreedor.IndexOf("IES", StringComparison.OrdinalIgnoreCase) >= 0 || tipoAcreedor.IndexOf("IESS", StringComparison.OrdinalIgnoreCase) >= 0 || tipoAcreedor.IndexOf("BIESS", StringComparison.OrdinalIgnoreCase) >= 0) tipoA = "IES";
                    else if (tipoAcreedor.IndexOf("ACC", StringComparison.OrdinalIgnoreCase) >= 0 || tipoAcreedor.IndexOf("accionista", StringComparison.OrdinalIgnoreCase) >= 0 || tipoAcreedor.IndexOf("socio", StringComparison.OrdinalIgnoreCase) >= 0) tipoA = "ACC";
                    else if (tipoAcreedor.IndexOf("DIV", StringComparison.OrdinalIgnoreCase) >= 0 || tipoAcreedor.IndexOf("dividendo", StringComparison.OrdinalIgnoreCase) >= 0) tipoA = "DIV";
                    else if (tipoAcreedor.IndexOf("TRA", StringComparison.OrdinalIgnoreCase) >= 0 || tipoAcreedor.IndexOf("matriz", StringComparison.OrdinalIgnoreCase) >= 0) tipoA = "TRA";
                    else if (tipoAcreedor.IndexOf("OTR", StringComparison.OrdinalIgnoreCase) >= 0 || tipoAcreedor.IndexOf("Otro", StringComparison.OrdinalIgnoreCase) >= 0) tipoA = "OTR";
                    else if (tipoAcreedor.IndexOf("CRE", StringComparison.OrdinalIgnoreCase) >= 0 || tipoAcreedor.IndexOf("mutuo", StringComparison.OrdinalIgnoreCase) >= 0) tipoA = "CRE";

                    string domVal = c.ContainsKey("domicilio") ? c["domicilio"] : string.Empty;
                    string ubicacion = (domVal.IndexOf("Exterior", StringComparison.OrdinalIgnoreCase) >= 0 || domVal.StartsWith("EXT", StringComparison.OrdinalIgnoreCase)) ? "EXT" : "ECU";
                    string pais = CodPais(c.ContainsKey("pais") ? c["pais"] : "Ecuador");
                    string rawNombreA = c.ContainsKey("nombreAcreedor") ? c["nombreAcreedor"] : (it.titulo ?? "ACREEDOR");
                    string nombreA = SanitizarNombreEntidad(rawNombreA, "ACREEDOR");
                    string ident = SanitizarNumIdent(c.ContainsKey("identificacion") ? c["identificacion"] : (c.ContainsKey("numeroIdentificacion") ? c["numeroIdentificacion"] : "9999999999"));
                    string tipoIdAcreedor = DeterminarTipoIdent(c.ContainsKey("tipoIdentificacion") ? c["tipoIdentificacion"] : string.Empty, ident);

                    sb.AppendLine("    <detallePasivo>");
                    sb.AppendLine("      <tipoAcreedor>" + tipoA + "</tipoAcreedor>");
                    sb.AppendLine("      <domicilioAcreedor>" + ubicacion + "</domicilioAcreedor>");
                    sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "      <valorDeuda>{0:0.00}</valorDeuda>", it.valor));
                    sb.AppendLine("      <paisAcreedor>" + pais + "</paisAcreedor>");
                    sb.AppendLine("      <nombreAcreedor>" + Esc(nombreA) + "</nombreAcreedor>");
                    sb.AppendLine("      <tipoIdentificacionAcreedor>" + tipoIdAcreedor + "</tipoIdentificacionAcreedor>");
                    sb.AppendLine("      <numeroIdentificacionAcreedor>" + Esc(ident) + "</numeroIdentificacionAcreedor>");
                    if (c.ContainsKey("registroBancoCentral") && !string.IsNullOrWhiteSpace(c["registroBancoCentral"]))
                    {
                        string rbc = SanitizarSoloDigitos(c["registroBancoCentral"]);
                        if (!string.IsNullOrWhiteSpace(rbc))
                            sb.AppendLine("      <numeroRegistroBancoCentral>" + Esc(rbc.Length > 12 ? rbc.Substring(0, 12) : rbc) + "</numeroRegistroBancoCentral>");
                    }
                    sb.AppendLine("      <partesRelacionadas>" + Rel(c.ContainsKey("parteRelacionada") ? c["parteRelacionada"] : "No") + "</partesRelacionadas>");
                    sb.AppendLine("    </detallePasivo>");
                }
                sb.AppendLine("  </pasivo>");
            }

            // Categoría H: Otros Activos
            var catH = registros.Where(r => r.categoria == "H").ToList();
            if (catH.Count > 0)
            {
                sb.AppendLine("  <otrosActivos>");
                foreach (var it in catH)
                {
                    var c = it.campos ?? new Dictionary<string, string>();
                    string ubicacionVal = c.ContainsKey("ubicacion") ? c["ubicacion"] : string.Empty;
                    string ubicacion = (ubicacionVal.IndexOf("Exterior", StringComparison.OrdinalIgnoreCase) >= 0 || ubicacionVal.StartsWith("EXT", StringComparison.OrdinalIgnoreCase)) ? "EXT" : "ECU";
                    string pais = CodPais(c.ContainsKey("pais") ? c["pais"] : "Ecuador");
                    string desc = SanitizarDescripcionActivo(c.ContainsKey("descripcion") && !string.IsNullOrWhiteSpace(c["descripcion"]) ? c["descripcion"] : (it.titulo ?? "OTRO ACTIVO"));
                    decimal valTotal = it.valor > 0m ? it.valor : 0.01m;

                    sb.AppendLine("    <detalleOtrosActivos>");
                    sb.AppendLine("      <ubicacion>" + ubicacion + "</ubicacion>");
                    sb.AppendLine("      <pais>" + pais + "</pais>");
                    sb.AppendLine("      <descripcion>" + Esc(desc) + "</descripcion>");
                    // decPat.xsd strictly requires <valorTotal> for otrosActivos (valorMayorCeroType)
                    sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "      <valorTotal>{0:0.00}</valorTotal>", valTotal));
                    if (aplicaRegularizacion)
                        sb.AppendLine("      <regularizacionActivos>2</regularizacionActivos>");
                    sb.AppendLine("    </detalleOtrosActivos>");
                }
                sb.AppendLine("  </otrosActivos>");
            }

            // Categoría F: Derechos
            var catF = registros.Where(r => r.categoria == "F").ToList();
            if (catF.Count > 0)
            {
                sb.AppendLine("  <derechos>");
                foreach (var it in catF)
                {
                    var c = it.campos ?? new Dictionary<string, string>();
                    string tipoDStr = c.ContainsKey("tipoDerecho") ? c["tipoDerecho"] : string.Empty;
                    string tipoD = "1";
                    if (tipoDStr.IndexOf("Uso", StringComparison.OrdinalIgnoreCase) >= 0) tipoD = "2";
                    else if (tipoDStr.IndexOf("Habitación", StringComparison.OrdinalIgnoreCase) >= 0 || tipoDStr.IndexOf("Habitacion", StringComparison.OrdinalIgnoreCase) >= 0) tipoD = "3";
                    else if (tipoDStr.IndexOf("intelectual", StringComparison.OrdinalIgnoreCase) >= 0) tipoD = "4";
                    else if (tipoDStr.IndexOf("Plusvalía", StringComparison.OrdinalIgnoreCase) >= 0 || tipoDStr.IndexOf("Plusvalia", StringComparison.OrdinalIgnoreCase) >= 0 || tipoDStr.IndexOf("goodwill", StringComparison.OrdinalIgnoreCase) >= 0) tipoD = "5";
                    else if (tipoDStr.IndexOf("patente", StringComparison.OrdinalIgnoreCase) >= 0 || tipoDStr.IndexOf("marca", StringComparison.OrdinalIgnoreCase) >= 0) tipoD = "6";
                    else if (tipoDStr.IndexOf("concesión", StringComparison.OrdinalIgnoreCase) >= 0 || tipoDStr.IndexOf("concesion", StringComparison.OrdinalIgnoreCase) >= 0) tipoD = "7";
                    else if (tipoDStr.IndexOf("Otro", StringComparison.OrdinalIgnoreCase) >= 0) tipoD = "8";

                    string ubicacionVal = c.ContainsKey("ubicacion") ? c["ubicacion"] : string.Empty;
                    string ubicacion = (ubicacionVal.IndexOf("Exterior", StringComparison.OrdinalIgnoreCase) >= 0 || ubicacionVal.StartsWith("EXT", StringComparison.OrdinalIgnoreCase)) ? "EXT" : "ECU";
                    string pais = CodPais(c.ContainsKey("pais") ? c["pais"] : "Ecuador");
                    decimal valDerecho = it.valor > 0m ? it.valor : 0.01m;

                    sb.AppendLine("    <detalleDerechos>");
                    sb.AppendLine("      <tipoDerecho>" + tipoD + "</tipoDerecho>");
                    sb.AppendLine("      <ubicacion>" + ubicacion + "</ubicacion>");
                    sb.AppendLine("      <pais>" + pais + "</pais>");
                    sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "      <valor>{0:0.00}</valor>", valDerecho));
                    if (aplicaRegularizacion)
                        sb.AppendLine("      <regularizacionActivos>2</regularizacionActivos>");
                    sb.AppendLine("    </detalleDerechos>");
                }
                sb.AppendLine("  </derechos>");
            }

            sb.AppendLine("</decPat>");
            return sb.ToString();
        }

        private static string Esc(string text)
        {
            return SecurityElement.Escape(text ?? string.Empty) ?? string.Empty;
        }

        private static string Rel(string text)
        {
            return (text ?? "").IndexOf("Sí", StringComparison.OrdinalIgnoreCase) >= 0 || (text ?? "").IndexOf("Si", StringComparison.OrdinalIgnoreCase) >= 0 ? "1" : "2";
        }

        private static string DeterminarTipoIdent(string text, string numIdent)
        {
            string t = (text ?? string.Empty).Trim();
            if (t == "04" || t.Equals("RUC", StringComparison.OrdinalIgnoreCase) || t.Equals("R", StringComparison.OrdinalIgnoreCase))
                return "R";
            if (t == "05" || t.Equals("Cédula", StringComparison.OrdinalIgnoreCase) || t.Equals("Cedula", StringComparison.OrdinalIgnoreCase) || t.Equals("C", StringComparison.OrdinalIgnoreCase))
                return "C";
            if (t == "06" || t.Equals("Pasaporte", StringComparison.OrdinalIgnoreCase) || t.Equals("P", StringComparison.OrdinalIgnoreCase))
                return "P";
            if (t == "08" || t.IndexOf("Exterior", StringComparison.OrdinalIgnoreCase) >= 0 || t.Equals("E", StringComparison.OrdinalIgnoreCase))
                return "E";

            string clean = SanitizarNumIdent(numIdent);
            if (clean.Length == 13 && clean.EndsWith("001"))
                return "R";
            if (clean.Length == 10)
                return "C";
            if (clean.Length > 10)
                return "R";
            return "C";
        }

        private static string SanitizarNumIdent(string texto)
        {
            if (string.IsNullOrWhiteSpace(texto)) return string.Empty;
            var sb = new StringBuilder();
            foreach (char ch in texto)
            {
                if (char.IsLetterOrDigit(ch))
                    sb.Append(ch);
            }
            string res = sb.ToString();
            return res.Length > 13 ? res.Substring(0, 13) : res;
        }

        private static string SanitizarSoloDigitos(string texto)
        {
            if (string.IsNullOrWhiteSpace(texto)) return string.Empty;
            var sb = new StringBuilder();
            foreach (char ch in texto)
            {
                if (char.IsDigit(ch))
                    sb.Append(ch);
            }
            return sb.ToString();
        }

        private static string SanitizarNombreXml(string texto)
        {
            if (string.IsNullOrWhiteSpace(texto)) return "CONTRIBUYENTE";
            string s = texto.Trim();
            s = s.Replace("Á", "A").Replace("É", "E").Replace("Í", "I").Replace("Ó", "O").Replace("Ú", "U")
                 .Replace("á", "a").Replace("é", "e").Replace("í", "i").Replace("ó", "o").Replace("ú", "u")
                 .Replace("Ü", "U").Replace("ü", "u");
            var sb = new StringBuilder();
            foreach (char ch in s)
            {
                if ((ch >= 'A' && ch <= 'Z') || (ch >= 'a' && ch <= 'z') || ch == 'ñ' || ch == 'Ñ' || ch == ' ')
                    sb.Append(ch);
            }
            string res = System.Text.RegularExpressions.Regex.Replace(sb.ToString(), @"\s+", " ").Trim();
            if (string.IsNullOrWhiteSpace(res)) return "CONTRIBUYENTE";
            return res.Length > 60 ? res.Substring(0, 60).Trim() : res;
        }

        private static string SanitizarNombreEntidad(string texto, string fallback)
        {
            if (string.IsNullOrWhiteSpace(texto)) return fallback ?? "ENTIDAD";
            string s = texto.Trim();
            s = s.Replace("Á", "A").Replace("É", "E").Replace("Í", "I").Replace("Ó", "O").Replace("Ú", "U")
                 .Replace("á", "a").Replace("é", "e").Replace("í", "i").Replace("ó", "o").Replace("ú", "u")
                 .Replace("Ü", "U").Replace("ü", "u");
            var sb = new StringBuilder();
            foreach (char ch in s)
            {
                if (char.IsLetterOrDigit(ch) || ch == 'ñ' || ch == 'Ñ' || ch == ' ')
                    sb.Append(ch);
            }
            string res = System.Text.RegularExpressions.Regex.Replace(sb.ToString(), @"\s+", " ").Trim();
            if (res.Length < 3) res = fallback ?? "ENTIDAD";
            return res.Length > 60 ? res.Substring(0, 60).Trim() : res;
        }

        private static string SanitizarDescripcionActivo(string texto)
        {
            if (string.IsNullOrWhiteSpace(texto)) return "OTRO ACTIVO";
            string s = texto.Trim();
            s = s.Replace("Á", "A").Replace("É", "E").Replace("Í", "I").Replace("Ó", "O").Replace("Ú", "U")
                 .Replace("á", "a").Replace("é", "e").Replace("í", "i").Replace("ó", "o").Replace("ú", "u")
                 .Replace("Ü", "U").Replace("ü", "u");
            var sb = new StringBuilder();
            foreach (char ch in s)
            {
                if (char.IsLetterOrDigit(ch) || ch == 'ñ' || ch == 'Ñ' || ch == ' ')
                    sb.Append(ch);
            }
            string res = System.Text.RegularExpressions.Regex.Replace(sb.ToString(), @"\s+", " ").Trim();
            if (res.Length < 4) res = (res + " ACTIVO").Trim();
            return res.Length > 30 ? res.Substring(0, 30).Trim() : res;
        }

        private static string SanitizarPlaca(string placa)
        {
            if (string.IsNullOrWhiteSpace(placa)) return "SINPLACA";
            var sb = new StringBuilder();
            foreach (char ch in placa)
            {
                if (char.IsLetterOrDigit(ch))
                    sb.Append(ch);
            }
            string res = sb.ToString();
            if (string.IsNullOrWhiteSpace(res)) return "SINPLACA";
            return res.Length > 30 ? res.Substring(0, 30) : res;
        }

        private static string SanitizarMoneda(string moneda)
        {
            if (string.IsNullOrWhiteSpace(moneda)) return "DOLAR";
            var sb = new StringBuilder();
            foreach (char ch in moneda)
            {
                if (char.IsLetter(ch) || ch == ' ')
                    sb.Append(ch);
            }
            string res = sb.ToString().Trim();
            if (res.Length < 3) return "DOLAR";
            return res.Length > 42 ? res.Substring(0, 42) : res;
        }

        private static string MapearCodigoJustificacion(string texto)
        {
            if (string.IsNullOrWhiteSpace(texto)) return string.Empty;
            string t = texto.Trim().ToUpperInvariant();
            int num;
            if (int.TryParse(t, out num) && num >= 1 && num <= 6) return num.ToString(CultureInfo.InvariantCulture);
            if (t.Contains("LOCAL")) return "1";
            if (t.Contains("EXTERIOR")) return "2";
            if (t.Contains("HERENCIA") || t.Contains("LEGADO") || t.Contains("DONACI")) return "3";
            if (t.Contains("LOTER") || t.Contains("RIFA")) return "4";
            if (t.Contains("CAPITAL") || t.Contains("GANANCIA")) return "5";
            if (t.Contains("OTRO")) return "6";
            return "1";
        }

        private static string CodProvincia(string prov)
        {
            if (string.IsNullOrWhiteSpace(prov)) return "217";
            string p = prov.Trim().ToUpperInvariant();
            if (p.Contains("AZUAY") || p == "01" || p == "1") return "201";
            if (p.Contains("BOLIVAR") || p.Contains("BOLÍVAR") || p == "02" || p == "2") return "202";
            if (p.Contains("CAÑAR") || p.Contains("CANAR") || p == "03" || p == "3") return "203";
            if (p.Contains("CARCHI") || p == "04" || p == "4") return "204";
            if (p.Contains("COTOPAXI") || p == "05" || p == "5") return "205";
            if (p.Contains("CHIMBORAZO") || p == "06" || p == "6") return "206";
            if (p.Contains("ORO") || p == "07" || p == "7") return "207";
            if (p.Contains("ESMERALDAS") || p == "08" || p == "8") return "208";
            if (p.Contains("GUAYAS") || p == "09" || p == "9") return "209";
            if (p.Contains("IMBABURA") || p == "10") return "210";
            if (p.Contains("LOJA") || p == "11") return "211";
            if (p.Contains("RIOS") || p.Contains("RÍOS") || p == "12") return "212";
            if (p.Contains("MANABI") || p.Contains("MANABÍ") || p == "13") return "213";
            if (p.Contains("MORONA") || p == "14") return "214";
            if (p.Contains("NAPO") || p == "15") return "215";
            if (p.Contains("PASTAZA") || p == "16") return "216";
            if (p.Contains("PICHINCHA") || p == "17") return "217";
            if (p.Contains("TUNGURAHUA") || p == "18") return "218";
            if (p.Contains("ZAMORA") || p == "19") return "219";
            if (p.Contains("GALAPAGOS") || p.Contains("GALÁPAGOS") || p == "20") return "220";
            if (p.Contains("SUCUMBIOS") || p.Contains("SUCUMBÍOS") || p == "21") return "221";
            if (p.Contains("ORELLANA") || p == "22") return "222";
            if (p.Contains("SANTO DOMINGO") || p == "23") return "223";
            if (p.Contains("SANTA ELENA") || p == "24") return "224";
            int num;
            if (int.TryParse(p, out num))
            {
                if (num >= 201 && num <= 225) return num.ToString(CultureInfo.InvariantCulture);
                if (num >= 1 && num <= 24) return (200 + num).ToString(CultureInfo.InvariantCulture);
            }
            return "217";
        }

        private static string CodCanton(string canton, string codProvincia)
        {
            if (string.IsNullOrWhiteSpace(canton)) return codProvincia + "01";
            string c = canton.Trim().ToUpperInvariant();
            int num;
            if (int.TryParse(c, out num) && c.Length == 5) return c;
            if (c.Contains("QUITO")) return "21701";
            if (c.Contains("GUAYAQUIL")) return "20901";
            if (c.Contains("CUENCA")) return "20101";
            if (c.Contains("AMBATO")) return "21801";
            if (c.Contains("SANTO DOMINGO")) return "22301";
            if (c.Contains("MACHALA")) return "20701";
            if (c.Contains("PORTOVIEJO")) return "21301";
            if (c.Contains("MANTA")) return "21308";
            if (c.Contains("LOJA")) return "21101";
            if (c.Contains("IBARRA")) return "21001";
            if (c.Contains("RIOBAMBA")) return "20601";
            if (c.Contains("ESMERALDAS")) return "20801";
            if (c.Contains("QUEVEDO")) return "21205";
            if (c.Contains("BABAHOYO")) return "21201";
            if (c.Contains("SAMBORONDON") || c.Contains("SAMBORONDÓN")) return "20910";
            if (c.Contains("DAULE")) return "20904";
            if (c.Contains("DURAN") || c.Contains("DURÁN")) return "20907";
            if (c.Contains("RUMIÑAHUI") || c.Contains("RUMINAHUI")) return "21705";
            if (c.Contains("MEJIA") || c.Contains("MEJÍA")) return "21703";
            if (c.Contains("CAYAMBE")) return "21702";
            if (c.Contains("LATACUNGA")) return "20501";
            if (c.Contains("TULCAN") || c.Contains("TULCÁN")) return "20401";
            return codProvincia + "01";
        }

        private static string CodPais(string pais)
        {
            string p = (pais ?? string.Empty).Trim().ToUpperInvariant();
            if (p.Contains("ECUADOR")) return "593";
            if (p.Contains("COLOMBIA")) return "105";
            if (p.Contains("PERU") || p.Contains("PERÚ")) return "120";
            if (p.Contains("CHILE")) return "108";
            if (p.Contains("ARGENTINA")) return "101";
            if (p.Contains("ESTADOS UNIDOS") || p.Contains("EEUU") || p.Contains("USA")) return "110";
            if (p.Contains("ESPAÑA") || p.Contains("ESPANA")) return "209";
            if (p.Contains("PANAMA") || p.Contains("PANAMÁ")) return "118";
            if (p.Contains("MEXICO") || p.Contains("MÉXICO")) return "116";
            if (p.Contains("ALEMANIA")) return "202";
            if (p.Contains("BRASIL")) return "103";
            if (p.Contains("BOLIVIA")) return "102";
            if (p.Contains("CANADA") || p.Contains("CANADÁ")) return "104";
            if (p.Contains("ITALIA")) return "219";
            if (p.Contains("FRANCIA")) return "211";
            if (p.Contains("REINO UNIDO") || p.Contains("INGLATERRA")) return "213";
            if (p.Contains("URUGUAY")) return "125";
            if (p.Contains("VENEZUELA")) return "126";
            if (p.Contains("COSTA RICA")) return "106";
            if (p.Contains("CUBA")) return "107";
            if (p.Contains("PARAGUAY")) return "119";
            int num;
            if (int.TryParse(p, out num) && p.Length >= 2 && p.Length <= 3) return p;
            return "593";
        }

        private static string ObtenerCodIfi(string inst)
        {
            if (string.IsNullOrWhiteSpace(inst)) return "1134";
            string s = inst.Trim();
            int dashIndex = s.IndexOf('-');
            if (dashIndex > 0)
            {
                string part = s.Substring(0, dashIndex).Trim();
                int num;
                if (int.TryParse(part, out num)) return part;
            }
            string upper = s.ToUpperInvariant();
            if (upper.Contains("PICHINCHA")) return "1027";
            if (upper.Contains("GUAYAQUIL")) return "1017";
            if (upper.Contains("PACIFICO") || upper.Contains("PACÍFICO")) return "1021";
            if (upper.Contains("PRODUBANCO")) return "1047";
            if (upper.Contains("BOLIVARIANO")) return "1032";
            if (upper.Contains("INTERNACIONAL")) return "1034";
            if (upper.Contains("AUSTRO")) return "1042";
            if (upper.Contains("SOLIDARIO")) return "1045";
            if (upper.Contains("RUMIÑAHUI") || upper.Contains("RUMINAHUI")) return "1046";
            if (upper.Contains("PROCREDIT")) return "1052";
            if (upper.Contains("LOJA")) return "1040";
            if (upper.Contains("MACHALA")) return "1041";
            if (upper.Contains("DINERS")) return "1051";
            if (upper.Contains("BANECUADOR")) return "1070";
            if (upper.Contains("BIESS")) return "1073";
            if (upper.Contains("JEP") || upper.Contains("PROGRESISTA")) return "2001";
            if (upper.Contains("POLICIA") || upper.Contains("POLICÍA")) return "2002";
            if (upper.Contains("29 DE OCTUBRE")) return "2003";
            return "1134";
        }

        private static decimal ObtenerDecimal(Dictionary<string, string> dic, string key, decimal defecto)
        {
            if (dic == null || !dic.ContainsKey(key)) return defecto;
            decimal v;
            if (decimal.TryParse(dic[key].Replace(",", "."), NumberStyles.Any, CultureInfo.InvariantCulture, out v))
                return v;
            return defecto;
        }

        public static bool EsAnexoPatrimonial(int idServicio, string descripcion = null)
        {
            if (idServicio == 52)
                return true;

            if (!string.IsNullOrWhiteSpace(descripcion))
            {
                string descUpper = descripcion.ToUpperInvariant();
                if (descUpper.Contains("PATRIMONIAL"))
                    return true;
            }

            try
            {
                using (var contexto = new Datos.DB_9AE444_facturacionAvEntities())
                {
                    var serv = contexto.GTSERVICIOS.FirstOrDefault(s => s.idServicio == idServicio);
                    if (serv != null && !string.IsNullOrWhiteSpace(serv.descripcion))
                    {
                        return serv.descripcion.ToUpperInvariant().Contains("PATRIMONIAL");
                    }
                }
            }
            catch
            {
            }

            return false;
        }

        public static bool ObtenerServicioAnterior(int idCliente, int idServicio, int anioActual, out int secAnterior, out string anioEncontrado)
        {
            secAnterior = 0;
            anioEncontrado = string.Empty;
            if (idCliente <= 0 || anioActual <= 1900)
                return false;

            int anioBuscado = anioActual - 1;
            string anioStr = anioBuscado.ToString(CultureInfo.InvariantCulture);

            try
            {
                using (var db = new Datos.DB_9AE444_facturacionAvEntities())
                {
                    var previo = db.GTCLIENTESSERVICIOS
                        .Where(s => s.idCliente == idCliente &&
                                    s.idServicio == idServicio &&
                                    s.anio == anioStr &&
                                    (s.estadoEliminado == null || s.estadoEliminado != "SI") &&
                                    s.estado != "ELIMINADO")
                        .OrderByDescending(s => s.sec)
                        .FirstOrDefault();

                    if (previo != null)
                    {
                        secAnterior = previo.sec;
                        anioEncontrado = previo.anio;
                        return true;
                    }
                }
            }
            catch
            {
            }
            return false;
        }

        public static string NormalizarTexto(string texto)
        {
            if (string.IsNullOrWhiteSpace(texto)) return "";
            string s = texto.Trim();
            s = s.Replace("VehÃ­culo", "Vehículo")
                 .Replace("VehÃ­culos", "Vehículos")
                 .Replace("vehÃ­culo", "vehículo")
                 .Replace("Vehiculo", "Vehículo")
                 .Replace("ContinuaciÃ³n", "Continuación")
                 .Replace("DeclaraciÃ³n", "Declaración")
                 .Replace("VariaciÃ³n", "Variación")
                 .Replace("Ã¡", "á")
                 .Replace("Ã©", "é")
                 .Replace("Ã­", "í")
                 .Replace("Ã³", "ó")
                 .Replace("Ãº", "ú")
                 .Replace("Ã±", "ñ")
                 .Replace("Ã‘", "Ñ");
            return s;
        }

        public static List<AnexoPatrimonialComparacionItem> CompararCategoria(
            string categoria,
            IList<AnexoPatrimonialRegistro> listaActual,
            IList<AnexoPatrimonialRegistro> listaAnterior)
        {
            var resultado = new List<AnexoPatrimonialComparacionItem>();
            string catUpper = (categoria ?? "").ToUpperInvariant();

            var actuales = (listaActual ?? new List<AnexoPatrimonialRegistro>())
                .Where(r => r != null && r.categoria == catUpper).ToList();
            var anteriores = (listaAnterior ?? new List<AnexoPatrimonialRegistro>())
                .Where(r => r != null && r.categoria == catUpper).ToList();

            Func<AnexoPatrimonialRegistro, string> extraerClave = (item) =>
            {
                if (item.campos != null)
                {
                    if (catUpper == "A")
                    {
                        string inst = item.campos.ContainsKey("nombreInstitucion") && !string.IsNullOrWhiteSpace(item.campos["nombreInstitucion"])
                            ? item.campos["nombreInstitucion"]
                            : (item.campos.ContainsKey("institucion") ? item.campos["institucion"] : "");
                        if (!string.IsNullOrWhiteSpace(inst)) return inst.Trim().ToUpperInvariant();
                        if (item.campos.ContainsKey("tipo")) return item.campos["tipo"].Trim().ToUpperInvariant();
                    }
                    else if (catUpper == "B")
                    {
                        if (item.campos.ContainsKey("nombreEntidad") && !string.IsNullOrWhiteSpace(item.campos["nombreEntidad"]))
                            return item.campos["nombreEntidad"].Trim().ToUpperInvariant();
                    }
                    else if (catUpper == "C")
                    {
                        string deudor = item.campos.ContainsKey("nombreDeudor") && !string.IsNullOrWhiteSpace(item.campos["nombreDeudor"])
                            ? item.campos["nombreDeudor"]
                            : (item.campos.ContainsKey("identificacion") ? item.campos["identificacion"] : "");
                        if (!string.IsNullOrWhiteSpace(deudor)) return deudor.Trim().ToUpperInvariant();
                    }
                    else if (catUpper == "D")
                    {
                        if (item.campos.ContainsKey("tipoBien") && !string.IsNullOrWhiteSpace(item.campos["tipoBien"]))
                            return item.campos["tipoBien"].Trim().ToUpperInvariant();
                    }
                    else if (catUpper == "E")
                    {
                        if (item.campos.ContainsKey("registro") && !string.IsNullOrWhiteSpace(item.campos["registro"]))
                            return item.campos["registro"].Trim().ToUpperInvariant();
                    }
                    else if (catUpper == "F")
                    {
                        if (item.campos.ContainsKey("tipoDerecho") && !string.IsNullOrWhiteSpace(item.campos["tipoDerecho"]))
                            return item.campos["tipoDerecho"].Trim().ToUpperInvariant();
                    }
                    else if (catUpper == "G")
                    {
                        if (item.campos.ContainsKey("claveCatastral") && !string.IsNullOrWhiteSpace(item.campos["claveCatastral"]))
                            return item.campos["claveCatastral"].Trim().ToUpperInvariant();
                    }
                    else if (catUpper == "H")
                    {
                        if (item.campos.ContainsKey("descripcion") && !string.IsNullOrWhiteSpace(item.campos["descripcion"]))
                            return item.campos["descripcion"].Trim().ToUpperInvariant();
                    }
                    else if (catUpper == "I")
                    {
                        string acreedor = item.campos.ContainsKey("nombreAcreedor") && !string.IsNullOrWhiteSpace(item.campos["nombreAcreedor"])
                            ? item.campos["nombreAcreedor"]
                            : (item.campos.ContainsKey("identificacion") ? item.campos["identificacion"] : "");
                        if (!string.IsNullOrWhiteSpace(acreedor)) return acreedor.Trim().ToUpperInvariant();
                    }
                }
                string fallback = (item.resumen ?? item.titulo ?? "").Trim().ToUpperInvariant();
                return string.IsNullOrWhiteSpace(fallback) ? item.id : fallback;
            };

            Func<AnexoPatrimonialRegistro, string> extraerDescripcion = (item) =>
            {
                if (item.campos != null)
                {
                    if (catUpper == "A")
                    {
                        string tipo = item.campos.ContainsKey("tipo") ? item.campos["tipo"] : "Efectivo / Inversión";
                        string inst = item.campos.ContainsKey("nombreInstitucion") ? item.campos["nombreInstitucion"] : "";
                        return (!string.IsNullOrWhiteSpace(inst) ? inst + " · " : "") + tipo;
                    }
                    if (catUpper == "B")
                    {
                        string tipo = item.campos.ContainsKey("tipoInversion") ? item.campos["tipoInversion"] : "Inversión";
                        string ent = item.campos.ContainsKey("nombreEntidad") ? item.campos["nombreEntidad"] : "";
                        return (!string.IsNullOrWhiteSpace(ent) ? ent + " · " : "") + tipo;
                    }
                    if (catUpper == "C")
                    {
                        string deudor = item.campos.ContainsKey("nombreDeudor") ? item.campos["nombreDeudor"] : "Deudor";
                        string tipo = item.campos.ContainsKey("tipoDeudor") ? item.campos["tipoDeudor"] : "";
                        return deudor + (!string.IsNullOrWhiteSpace(tipo) ? " (" + tipo + ")" : "");
                    }
                    if (catUpper == "D")
                    {
                        string tipo = item.campos.ContainsKey("tipoBien") ? item.campos["tipoBien"] : "Bien mueble";
                        tipo = NormalizarTexto(tipo);

                        string res = NormalizarTexto(item.resumen ?? item.titulo ?? "");
                        if (!string.IsNullOrWhiteSpace(res) && !res.Equals(tipo, StringComparison.OrdinalIgnoreCase) && !res.StartsWith("pat-", StringComparison.OrdinalIgnoreCase))
                        {
                            return res + " (" + tipo + ")";
                        }
                        return tipo;
                    }
                    if (catUpper == "E")
                    {
                        string tipo = item.campos.ContainsKey("tipoVehiculo") ? item.campos["tipoVehiculo"] : "Vehículo motorizado";
                        tipo = NormalizarTexto(tipo);

                        string desc = "";
                        if (item.campos.ContainsKey("descripcion") && !string.IsNullOrWhiteSpace(item.campos["descripcion"]))
                        {
                            desc = NormalizarTexto(item.campos["descripcion"]);
                        }
                        else
                        {
                            string res = NormalizarTexto(item.resumen ?? item.titulo ?? "");
                            if (!string.IsNullOrWhiteSpace(res) && !res.Equals(tipo, StringComparison.OrdinalIgnoreCase) && !res.StartsWith("pat-", StringComparison.OrdinalIgnoreCase))
                            {
                                desc = res;
                            }
                        }

                        if (!string.IsNullOrWhiteSpace(desc))
                        {
                            return desc + " · " + tipo;
                        }
                        return tipo;
                    }
                    if (catUpper == "F")
                    {
                        string tipo = item.campos.ContainsKey("tipoDerecho") ? item.campos["tipoDerecho"] : "Derecho";
                        return tipo;
                    }
                    if (catUpper == "G")
                    {
                        string tipo = item.campos.ContainsKey("tipoInmueble") ? item.campos["tipoInmueble"] : "Inmueble";
                        string can = item.campos.ContainsKey("canton") ? item.campos["canton"] : "";
                        string res = NormalizarTexto(item.resumen ?? item.titulo ?? "");
                        tipo = NormalizarTexto(tipo);
                        can = NormalizarTexto(can);

                        if (!string.IsNullOrWhiteSpace(res) && !res.Equals(tipo, StringComparison.OrdinalIgnoreCase) && !res.StartsWith("pat-", StringComparison.OrdinalIgnoreCase))
                        {
                            return res + (!string.IsNullOrWhiteSpace(can) && !res.ToLower().Contains(can.ToLower()) ? " - " + can : "");
                        }
                        return (tipo + (!string.IsNullOrWhiteSpace(can) ? " - " + can : "")).Trim();
                    }
                    if (catUpper == "H")
                    {
                        string desc = item.campos.ContainsKey("descripcion") ? item.campos["descripcion"] : "Otro activo";
                        return desc;
                    }
                    if (catUpper == "I")
                    {
                        string acreedor = item.campos.ContainsKey("nombreAcreedor") ? item.campos["nombreAcreedor"] : "Acreedor";
                        string tipo = item.campos.ContainsKey("tipoAcreedor") ? item.campos["tipoAcreedor"] : "";
                        return acreedor + (!string.IsNullOrWhiteSpace(tipo) ? " (" + tipo + ")" : "");
                    }
                }
                string fb = NormalizarTexto(string.IsNullOrWhiteSpace(item.resumen) ? item.titulo ?? "Sin descripción" : item.resumen);
                return string.IsNullOrWhiteSpace(fb) ? "Sin descripción" : fb;
            };

            Func<AnexoPatrimonialRegistro, string> extraerUbicacion = (item) =>
            {
                if (item.campos != null)
                {
                    string prov = item.campos.ContainsKey("provincia") ? NormalizarTexto(item.campos["provincia"]) : "";
                    string can = item.campos.ContainsKey("canton") ? NormalizarTexto(item.campos["canton"]) : "";
                    if (!string.IsNullOrWhiteSpace(prov) || !string.IsNullOrWhiteSpace(can))
                        return (prov + " / " + can).Trim(' ', '/');
                    if (item.campos.ContainsKey("domicilio")) return NormalizarTexto(item.campos["domicilio"]);
                    if (item.campos.ContainsKey("ubicacion")) return NormalizarTexto(item.campos["ubicacion"]);
                    if (item.campos.ContainsKey("pais")) return NormalizarTexto(item.campos["pais"]);
                }
                return "Ecuador";
            };

            var procesadosAnteriores = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (var act in actuales)
            {
                string key = extraerClave(act);
                var ant = anteriores.FirstOrDefault(a => !procesadosAnteriores.Contains(a.id) && extraerClave(a).Equals(key, StringComparison.OrdinalIgnoreCase));

                var itemComp = new AnexoPatrimonialComparacionItem
                {
                    Uid = act.id,
                    Categoria = catUpper,
                    Identificador = key,
                    Descripcion = extraerDescripcion(act),
                    Ubicacion = extraerUbicacion(act),
                    ValorActual = act.valor,
                    Observaciones = (act.campos != null && act.campos.ContainsKey("observaciones")) ? act.campos["observaciones"] : ""
                };

                if (ant != null)
                {
                    procesadosAnteriores.Add(ant.id);
                    itemComp.EstadoComparativo = "Continuación";
                    itemComp.ValorAnterior = ant.valor;
                    itemComp.VariacionMonto = act.valor - ant.valor;
                    itemComp.VariacionPorcentaje = ant.valor > 0 ? Math.Round((act.valor - ant.valor) / ant.valor * 100m, 2) : 0m;
                }
                else
                {
                    itemComp.EstadoComparativo = "Nuevo";
                    itemComp.ValorAnterior = 0m;
                    itemComp.VariacionMonto = act.valor;
                    itemComp.VariacionPorcentaje = 100m;
                }
                resultado.Add(itemComp);
            }

            foreach (var ant in anteriores)
            {
                if (procesadosAnteriores.Contains(ant.id))
                    continue;

                string key = extraerClave(ant);
                var itemBaja = new AnexoPatrimonialComparacionItem
                {
                    Uid = ant.id,
                    Categoria = catUpper,
                    Identificador = key,
                    Descripcion = extraerDescripcion(ant),
                    Ubicacion = extraerUbicacion(ant),
                    EstadoComparativo = "Dado de baja",
                    ValorAnterior = ant.valor,
                    ValorActual = 0m,
                    VariacionMonto = -ant.valor,
                    VariacionPorcentaje = -100m,
                    Observaciones = "No registrado en la declaración actual"
                };
                resultado.Add(itemBaja);
            }

            return resultado;
        }

        public static void CalcularVariacionPatrimonial(
            IList<AnexoPatrimonialRegistro> listaActual,
            IList<AnexoPatrimonialRegistro> listaAnterior,
            out decimal patrimonioActual,
            out decimal patrimonioAnterior,
            out decimal crecimiento,
            out decimal decrecimiento,
            out bool requiereJustificacion,
            out string justificacionActual)
        {
            decimal actActual = (listaActual ?? new List<AnexoPatrimonialRegistro>())
                .Where(r => r != null && r.categoria != "I" && r.categoria != "J")
                .Sum(r => r.valor);
            decimal pasActual = (listaActual ?? new List<AnexoPatrimonialRegistro>())
                .Where(r => r != null && r.categoria == "I")
                .Sum(r => r.valor);
            patrimonioActual = actActual - pasActual;

            decimal actAnterior = (listaAnterior ?? new List<AnexoPatrimonialRegistro>())
                .Where(r => r != null && r.categoria != "I" && r.categoria != "J")
                .Sum(r => r.valor);
            decimal pasAnterior = (listaAnterior ?? new List<AnexoPatrimonialRegistro>())
                .Where(r => r != null && r.categoria == "I")
                .Sum(r => r.valor);
            patrimonioAnterior = actAnterior - pasAnterior;

            var recJActual = (listaActual ?? new List<AnexoPatrimonialRegistro>())
                .FirstOrDefault(r => r != null && r.categoria == "J");
            if (patrimonioAnterior == 0 && recJActual != null && recJActual.campos != null && recJActual.campos.ContainsKey("anioAnterior"))
            {
                decimal valAnt;
                if (decimal.TryParse(recJActual.campos["anioAnterior"], NumberStyles.Any, CultureInfo.InvariantCulture, out valAnt))
                {
                    patrimonioAnterior = valAnt;
                }
            }

            decimal diff = patrimonioActual - patrimonioAnterior;
            if (diff > 0)
            {
                crecimiento = diff;
                decrecimiento = 0m;
                requiereJustificacion = true;
            }
            else if (diff < 0)
            {
                crecimiento = 0m;
                decrecimiento = Math.Abs(diff);
                requiereJustificacion = false;
            }
            else
            {
                crecimiento = 0m;
                decrecimiento = 0m;
                requiereJustificacion = false;
            }

            justificacionActual = string.Empty;
            if (recJActual != null && recJActual.campos != null && recJActual.campos.ContainsKey("justificVariacion"))
            {
                justificacionActual = recJActual.campos["justificVariacion"] ?? string.Empty;
            }
        }

        public static bool GuardarJustificacionVariacion(int idClienteServicio, string justificVariacion, int idUsuario, out string error)
        {
            error = string.Empty;
            if (idClienteServicio <= 0)
            {
                error = "Identificador de servicio no válido.";
                return false;
            }

            string jsonActual = Cargar(idClienteServicio, out error);
            var registros = LeerPayload(jsonActual);
            var recJ = registros.FirstOrDefault(r => r.categoria == "J");
            if (recJ == null)
            {
                recJ = new AnexoPatrimonialRegistro
                {
                    id = Guid.NewGuid().ToString("N"),
                    categoria = "J",
                    titulo = "Patrimonio y Declaración DIMM",
                    resumen = "Resumen de declaración",
                    valor = 0m,
                    campos = new Dictionary<string, string>()
                };
                registros.Add(recJ);
            }
            if (recJ.campos == null)
                recJ.campos = new Dictionary<string, string>();

            recJ.campos["justificVariacion"] = justificVariacion ?? string.Empty;

            string nuevoJson = CrearSerializador().Serialize(registros);
            return Guardar(idClienteServicio, idUsuario, nuevoJson, out error);
        }

        public static AnexoPatrimonialEstadoAnalisis ObtenerEstadoAnalisis(int idClienteServicio)
        {
            var res = new AnexoPatrimonialEstadoAnalisis();
            if (idClienteServicio <= 0) return res;

            string error;
            string json = Cargar(idClienteServicio, out error);
            var registros = LeerPayload(json);
            var recJ = registros.FirstOrDefault(r => r.categoria == "J");
            if (recJ != null && recJ.campos != null)
            {
                res.DineroConfirmado = recJ.campos.ContainsKey("analisis_dinero_confirmado") && recJ.campos["analisis_dinero_confirmado"] == "1";
                res.CapitalConfirmado = recJ.campos.ContainsKey("analisis_capital_confirmado") && recJ.campos["analisis_capital_confirmado"] == "1";
                res.CobrarConfirmado = recJ.campos.ContainsKey("analisis_cobrar_confirmado") && recJ.campos["analisis_cobrar_confirmado"] == "1";
                res.MueblesConfirmado = recJ.campos.ContainsKey("analisis_muebles_confirmado") && recJ.campos["analisis_muebles_confirmado"] == "1";
                res.VehiculosConfirmado = recJ.campos.ContainsKey("analisis_vehiculos_confirmado") && recJ.campos["analisis_vehiculos_confirmado"] == "1";
                res.DerechosConfirmado = recJ.campos.ContainsKey("analisis_derechos_confirmado") && recJ.campos["analisis_derechos_confirmado"] == "1";
                res.InmueblesConfirmado = recJ.campos.ContainsKey("analisis_inmuebles_confirmado") && recJ.campos["analisis_inmuebles_confirmado"] == "1";
                res.OtrosActivosConfirmado = recJ.campos.ContainsKey("analisis_otrosactivos_confirmado") && recJ.campos["analisis_otrosactivos_confirmado"] == "1";
                res.PasivosConfirmado = recJ.campos.ContainsKey("analisis_pasivos_confirmado") && recJ.campos["analisis_pasivos_confirmado"] == "1";
                res.JustificacionVariacion = recJ.campos.ContainsKey("justificVariacion") ? recJ.campos["justificVariacion"] : "";
                res.AnalisisConfirmado = recJ.campos.ContainsKey("analisis_confirmado") && recJ.campos["analisis_confirmado"] == "1";
                res.ConfirmadoPor = recJ.campos.ContainsKey("analisis_confirmado_por") ? recJ.campos["analisis_confirmado_por"] : "";
                res.FechaConfirmacion = recJ.campos.ContainsKey("analisis_fecha_confirmacion") ? recJ.campos["analisis_fecha_confirmacion"] : "";
                res.ArchivoGenerado = recJ.campos.ContainsKey("analisis_archivo_generado") && recJ.campos["analisis_archivo_generado"] == "1";
                res.FechaArchivo = recJ.campos.ContainsKey("analisis_fecha_archivo") ? recJ.campos["analisis_fecha_archivo"] : "";
                res.Observaciones = recJ.campos.ContainsKey("analisis_observaciones") ? recJ.campos["analisis_observaciones"] : "";
            }
            return res;
        }

        public static bool GuardarEstadoAnalisis(int idClienteServicio, AnexoPatrimonialEstadoAnalisis estado, int idUsuario, out string error)
        {
            error = string.Empty;
            if (idClienteServicio <= 0 || estado == null)
            {
                error = "Datos de servicio o estado no válidos.";
                return false;
            }

            string jsonActual = Cargar(idClienteServicio, out error);
            var registros = LeerPayload(jsonActual);
            var recJ = registros.FirstOrDefault(r => r.categoria == "J");
            if (recJ == null)
            {
                recJ = new AnexoPatrimonialRegistro
                {
                    id = Guid.NewGuid().ToString("N"),
                    categoria = "J",
                    titulo = "Patrimonio y Declaración DIMM",
                    resumen = "Resumen de declaración",
                    valor = 0m,
                    campos = new Dictionary<string, string>()
                };
                registros.Add(recJ);
            }
            if (recJ.campos == null)
                recJ.campos = new Dictionary<string, string>();

            recJ.campos["analisis_dinero_confirmado"] = estado.DineroConfirmado ? "1" : "0";
            recJ.campos["analisis_capital_confirmado"] = estado.CapitalConfirmado ? "1" : "0";
            recJ.campos["analisis_cobrar_confirmado"] = estado.CobrarConfirmado ? "1" : "0";
            recJ.campos["analisis_muebles_confirmado"] = estado.MueblesConfirmado ? "1" : "0";
            recJ.campos["analisis_vehiculos_confirmado"] = estado.VehiculosConfirmado ? "1" : "0";
            recJ.campos["analisis_derechos_confirmado"] = estado.DerechosConfirmado ? "1" : "0";
            recJ.campos["analisis_inmuebles_confirmado"] = estado.InmueblesConfirmado ? "1" : "0";
            recJ.campos["analisis_otrosactivos_confirmado"] = estado.OtrosActivosConfirmado ? "1" : "0";
            recJ.campos["analisis_pasivos_confirmado"] = estado.PasivosConfirmado ? "1" : "0";
            if (!string.IsNullOrWhiteSpace(estado.JustificacionVariacion))
                recJ.campos["justificVariacion"] = estado.JustificacionVariacion;
            recJ.campos["analisis_confirmado"] = estado.AnalisisConfirmado ? "1" : "0";
            recJ.campos["analisis_confirmado_por"] = estado.ConfirmadoPor ?? "";
            recJ.campos["analisis_fecha_confirmacion"] = estado.FechaConfirmacion ?? "";
            recJ.campos["analisis_archivo_generado"] = estado.ArchivoGenerado ? "1" : "0";
            recJ.campos["analisis_fecha_archivo"] = estado.FechaArchivo ?? "";
            recJ.campos["analisis_observaciones"] = estado.Observaciones ?? "";

            string nuevoJson = CrearSerializador().Serialize(registros);
            return Guardar(idClienteServicio, idUsuario, nuevoJson, out error);
        }

        public static string SanitizarNombreArchivo(string nombre)
        {
            if (string.IsNullOrWhiteSpace(nombre))
                return "ANEXO_PATRIMONIAL";

            string s = nombre.Trim().ToUpperInvariant();
            s = s.Replace("Á", "A").Replace("É", "E").Replace("Í", "I").Replace("Ó", "O").Replace("Ú", "U").Replace("Ñ", "N");
            foreach (char c in Path.GetInvalidFileNameChars())
            {
                s = s.Replace(c, '_');
            }
            s = s.Replace(' ', '_').Replace('.', '_').Replace(',', '_').Replace('-', '_');
            while (s.Contains("__"))
                s = s.Replace("__", "_");
            return s.Trim('_');
        }

        public static bool GenerarZipDecPat(int idClienteServicio, out string nombreArchivoZip, out byte[] zipBytes, out string error)
        {
            nombreArchivoZip = string.Empty;
            zipBytes = null;
            error = string.Empty;

            string xml = GenerarXmlDecPat(idClienteServicio, out error);
            if (!string.IsNullOrWhiteSpace(error) || string.IsNullOrWhiteSpace(xml))
            {
                if (string.IsNullOrWhiteSpace(error)) error = "No se pudo generar el contenido XML del anexo patrimonial.";
                return false;
            }

            string nombreCliente = "";
            try
            {
                using (var db = new Datos.DB_9AE444_facturacionAvEntities())
                {
                    var cs = db.GTCLIENTESSERVICIOS.FirstOrDefault(c => c.sec == idClienteServicio);
                    if (cs != null && cs.idCliente.HasValue)
                    {
                        var cli = db.CLIENTES.FirstOrDefault(c => c.codCliente == cs.idCliente.Value);
                        if (cli != null)
                            nombreCliente = cli.nombreRazonSocial ?? "";
                    }
                }
            }
            catch
            {
            }

            if (string.IsNullOrWhiteSpace(nombreCliente))
            {
                string json = Cargar(idClienteServicio, out error);
                var regs = LeerPayload(json);
                var rJ = regs.FirstOrDefault(r => r.categoria == "J");
                if (rJ != null && rJ.campos != null && rJ.campos.ContainsKey("xmlNombre"))
                    nombreCliente = rJ.campos["xmlNombre"];
            }

            string nombreLimpio = SanitizarNombreArchivo(nombreCliente);
            nombreArchivoZip = nombreLimpio + ".zip";
            string nombreXmlInterno = nombreLimpio + ".xml";

            try
            {
                using (var memoryStream = new MemoryStream())
                {
                    using (var archive = new ZipArchive(memoryStream, ZipArchiveMode.Create, true))
                    {
                        var entry = archive.CreateEntry(nombreXmlInterno, CompressionLevel.Optimal);
                        entry.LastWriteTime = new DateTimeOffset(2000, 1, 1, 0, 0, 0, TimeSpan.Zero);
                        using (var entryStream = entry.Open())
                        using (var writer = new StreamWriter(entryStream, Encoding.UTF8))
                        {
                            writer.Write(xml);
                        }
                    }
                    zipBytes = memoryStream.ToArray();
                    return true;
                }
            }
            catch (Exception ex)
            {
                error = "Error al comprimir el archivo ZIP: " + ex.Message;
                return false;
            }
        }
    }

    public sealed class AnexoPatrimonialComparacionItem
    {
        public string Uid { get; set; }
        public string Categoria { get; set; }
        public string Identificador { get; set; }
        public string Descripcion { get; set; }
        public string Ubicacion { get; set; }
        public string EstadoComparativo { get; set; } // "Continuación", "Nuevo", "Dado de baja"
        public decimal ValorAnterior { get; set; }
        public decimal ValorActual { get; set; }
        public decimal VariacionMonto { get; set; }
        public decimal VariacionPorcentaje { get; set; }
        public string Observaciones { get; set; }
    }

    public sealed class AnexoPatrimonialEstadoAnalisis
    {
        public bool DineroConfirmado { get; set; }
        public bool CapitalConfirmado { get; set; }
        public bool CobrarConfirmado { get; set; }
        public bool MueblesConfirmado { get; set; }
        public bool VehiculosConfirmado { get; set; }
        public bool DerechosConfirmado { get; set; }
        public bool InmueblesConfirmado { get; set; }
        public bool OtrosActivosConfirmado { get; set; }
        public bool PasivosConfirmado { get; set; }
        public string JustificacionVariacion { get; set; }
        public bool RequiereJustificacion { get; set; }
        public bool AnalisisConfirmado { get; set; }
        public string ConfirmadoPor { get; set; }
        public string FechaConfirmacion { get; set; }
        public bool ArchivoGenerado { get; set; }
        public string FechaArchivo { get; set; }
        public string Observaciones { get; set; }

        public bool VariacionValida
        {
            get { return !RequiereJustificacion || !string.IsNullOrWhiteSpace(JustificacionVariacion); }
        }

        public bool PuedeConfirmarAnalisis
        {
            get
            {
                return DineroConfirmado && CapitalConfirmado && CobrarConfirmado &&
                       MueblesConfirmado && VehiculosConfirmado && DerechosConfirmado &&
                       InmueblesConfirmado && OtrosActivosConfirmado && PasivosConfirmado &&
                       VariacionValida;
            }
        }

        public bool PuedeFinalizar
        {
            get { return ArchivoGenerado || (AnalisisConfirmado && ArchivoGenerado); }
        }
    }
}
