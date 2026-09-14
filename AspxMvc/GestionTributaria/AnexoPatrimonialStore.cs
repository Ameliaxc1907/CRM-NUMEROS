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

                        transaccion.Commit();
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

            return GenerarXmlDecPatDesdeJson(json, out error);
        }

        public static string GenerarXmlDecPatDesdeJson(string json, out string error)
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

            string anio = jCampos.ContainsKey("xmlAnio") && !string.IsNullOrWhiteSpace(jCampos["xmlAnio"]) ? jCampos["xmlAnio"] : DateTime.Now.Year.ToString(CultureInfo.InvariantCulture);
            string tipoDec = jCampos.ContainsKey("xmlTipoDec") && !string.IsNullOrWhiteSpace(jCampos["xmlTipoDec"]) ? jCampos["xmlTipoDec"] : "IND";
            string tipoIdent = jCampos.ContainsKey("xmlTipoIdent") && !string.IsNullOrWhiteSpace(jCampos["xmlTipoIdent"]) ? jCampos["xmlTipoIdent"] : "R";
            string numIdent = jCampos.ContainsKey("xmlNumIdent") ? jCampos["xmlNumIdent"] : "";
            string nombre = jCampos.ContainsKey("xmlNombre") ? jCampos["xmlNombre"] : "";
            string poseeConyuge = jCampos.ContainsKey("xmlPoseeConyuge") && !string.IsNullOrWhiteSpace(jCampos["xmlPoseeConyuge"]) ? jCampos["xmlPoseeConyuge"] : (tipoDec == "CON" ? "SI" : "NO");
            string tipoIdentConyuge = jCampos.ContainsKey("xmlTipoIdentConyuge") ? jCampos["xmlTipoIdentConyuge"] : "C";
            string numIdentConyuge = jCampos.ContainsKey("xmlNumIdentConyuge") ? jCampos["xmlNumIdentConyuge"] : "";
            string nombreConyuge = jCampos.ContainsKey("xmlNombreConyuge") ? jCampos["xmlNombreConyuge"] : "";
            string regularizacion = jCampos.ContainsKey("xmlRegularizacion") && !string.IsNullOrWhiteSpace(jCampos["xmlRegularizacion"]) ? jCampos["xmlRegularizacion"] : "2";

            decimal sumActivos = registros.Where(r => "ABCDEFGH".Contains(r.categoria)).Sum(r => r.valor);
            decimal sumPasivos = registros.Where(r => r.categoria == "I").Sum(r => r.valor);
            decimal sumPatrimonio = sumActivos - sumPasivos;

            decimal totalCreditos = registros.Where(r => r.categoria == "C").Sum(r => r.valor);
            decimal totalDerechos = registros.Where(r => r.categoria == "F").Sum(r => r.valor);

            decimal valHijos = ObtenerDecimal(jCampos, "atribuibleHijos", 0m);
            decimal valConyugal = ObtenerDecimal(jCampos, "sociedadConyugal", 0m);
            decimal valIndividual = ObtenerDecimal(jCampos, "individual", sumPatrimonio);
            decimal valAnterior = ObtenerDecimal(jCampos, "anioAnterior", 0m);
            decimal crecimiento = sumPatrimonio > valAnterior ? (sumPatrimonio - valAnterior) : 0m;
            string justific = jCampos.ContainsKey("justificVariacion") ? jCampos["justificVariacion"] : "";

            StringBuilder sb = new StringBuilder();
            sb.AppendLine("<?xml version=\"1.0\" encoding=\"UTF-8\"?>");
            sb.AppendLine("<decPat>");
            sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "  <anio>{0}</anio>", Esc(anio)));
            sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "  <tipoDec>{0}</tipoDec>", Esc(tipoDec)));
            sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "  <tipoIdent>{0}</tipoIdent>", Esc(tipoIdent)));
            sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "  <numIdent>{0}</numIdent>", Esc(numIdent)));
            sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "  <nombre>{0}</nombre>", Esc(nombre)));
            if (tipoDec == "CON" && poseeConyuge == "SI" && !string.IsNullOrWhiteSpace(numIdentConyuge))
            {
                sb.AppendLine("  <conyuge>");
                sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "    <tipoIdent>{0}</tipoIdent>", Esc(tipoIdentConyuge)));
                sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "    <numIdent>{0}</numIdent>", Esc(numIdentConyuge)));
                sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "    <nombre>{0}</nombre>", Esc(nombreConyuge)));
                sb.AppendLine("  </conyuge>");
            }
            sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "  <regularizacionActivos>{0}</regularizacionActivos>", Esc(regularizacion)));
            sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "  <totalCreditos>{0:0.00}</totalCreditos>", totalCreditos));
            sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "  <totalDerechos>{0:0.00}</totalDerechos>", totalDerechos));

            sb.AppendLine("  <patrimonio>");
            sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "    <totalDeclarado>{0:0.00}</totalDeclarado>", sumPatrimonio));
            sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "    <atribuibleHijos>{0:0.00}</atribuibleHijos>", valHijos));
            sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "    <sociedadConyugal>{0:0.00}</sociedadConyugal>", valConyugal));
            sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "    <individual>{0:0.00}</individual>", valIndividual));
            sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "    <anioAnterior>{0:0.00}</anioAnterior>", valAnterior));
            sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "    <crecimientoPat>{0:0.00}</crecimientoPat>", crecimiento));
            if (crecimiento > 0m && !string.IsNullOrWhiteSpace(justific))
            {
                sb.AppendLine("    <justificacion>");
                sb.AppendLine("      <detalleJustificacion>");
                sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "        <justificVariacion>{0}</justificVariacion>", Esc(justific)));
                sb.AppendLine("      </detalleJustificacion>");
                sb.AppendLine("    </justificacion>");
            }
            sb.AppendLine("  </patrimonio>");

            var catA = registros.Where(r => r.categoria == "A").ToList();
            if (catA.Count > 0)
            {
                sb.AppendLine("  <dinero>");
                foreach (var it in catA)
                {
                    var c = it.campos ?? new Dictionary<string, string>();
                    string tipoIngreso = c.ContainsKey("tipoIngreso") ? c["tipoIngreso"] : "";
                    string dineroEn = (tipoIngreso.IndexOf("Instituciones", StringComparison.OrdinalIgnoreCase) >= 0 || tipoIngreso.StartsWith("IFI", StringComparison.OrdinalIgnoreCase)) ? "IFI" : ((tipoIngreso.IndexOf("depositarios", StringComparison.OrdinalIgnoreCase) >= 0 || tipoIngreso.StartsWith("OTR", StringComparison.OrdinalIgnoreCase)) ? "OTR" : "EFE");
                    string tipo = c.ContainsKey("tipo") ? c["tipo"].ToUpperInvariant() : "";
                    string tipoInv = tipo.Contains("INVERSION") ? "2" : (tipo.Contains("AHORRO") ? "3" : (tipo.Contains("CORRIENTE") ? "4" : (tipo.Contains("OTRO") ? "5" : "1")));
                    string ubicacionVal = c.ContainsKey("ubicacion") ? c["ubicacion"] : "";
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
                    string moneda = c.ContainsKey("moneda") && c["moneda"] == "USD" ? "DOLAR" : (c.ContainsKey("moneda") ? c["moneda"] : "DOLAR");
                    sb.AppendLine("      <tipoMoneda>" + Esc(moneda) + "</tipoMoneda>");
                    sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "      <saldo>{0:0.00}</saldo>", it.valor));
                    sb.AppendLine("      <partesRelacionadas>" + Rel(c.ContainsKey("parteRelacionada") ? c["parteRelacionada"] : "No") + "</partesRelacionadas>");
                    sb.AppendLine("      <regularizacionActivos>2</regularizacionActivos>");
                    sb.AppendLine("    </detalleDinero>");
                }
                sb.AppendLine("  </dinero>");
            }

            var catB = registros.Where(r => r.categoria == "B").ToList();
            if (catB.Count > 0)
            {
                sb.AppendLine("  <inversiones>");
                foreach (var it in catB)
                {
                    var c = it.campos ?? new Dictionary<string, string>();
                    string tipoInvStr = c.ContainsKey("tipoInversion") ? c["tipoInversion"] : "";
                    string tipoInv = tipoInvStr.IndexOf("Fondos de inversión", StringComparison.OrdinalIgnoreCase) >= 0 ? "2" : (tipoInvStr.IndexOf("Fideicomisos", StringComparison.OrdinalIgnoreCase) >= 0 ? "3" : (tipoInvStr.IndexOf("complementarios", StringComparison.OrdinalIgnoreCase) >= 0 ? "4" : (tipoInvStr.IndexOf("sin fines", StringComparison.OrdinalIgnoreCase) >= 0 ? "5" : "1")));
                    string ubicacionVal = c.ContainsKey("ubicacion") ? c["ubicacion"] : "";
                    string ubicacion = (ubicacionVal.IndexOf("Exterior", StringComparison.OrdinalIgnoreCase) >= 0 || ubicacionVal.StartsWith("EXT", StringComparison.OrdinalIgnoreCase)) ? "EXT" : "ECU";
                    string pais = CodPais(c.ContainsKey("pais") ? c["pais"] : "Ecuador");
                    string nombreE = c.ContainsKey("nombreEntidad") ? c["nombreEntidad"] : "EMPRESA";
                    sb.AppendLine("    <detalleInversiones>");
                    sb.AppendLine("      <tipoInversion>" + tipoInv + "</tipoInversion>");
                    sb.AppendLine("      <ubicacion>" + ubicacion + "</ubicacion>");
                    sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "      <valor>{0:0.00}</valor>", it.valor));
                    sb.AppendLine("      <codpais>" + pais + "</codpais>");
                    sb.AppendLine("      <nombempresa>" + Esc(nombreE) + "</nombempresa>");
                    if (c.ContainsKey("porcentaje") && !string.IsNullOrWhiteSpace(c["porcentaje"]))
                    {
                        decimal pct;
                        if (decimal.TryParse(c["porcentaje"].Replace(",", "."), NumberStyles.Any, CultureInfo.InvariantCulture, out pct))
                            sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "      <porcentpart>{0:0.000000}</porcentpart>", pct));
                    }
                    if (c.ContainsKey("numeroAcciones") && !string.IsNullOrWhiteSpace(c["numeroAcciones"]))
                        sb.AppendLine("      <numAcc>" + Esc(c["numeroAcciones"]) + "</numAcc>");
                    sb.AppendLine("      <relacionadas>" + Rel(c.ContainsKey("parteRelacionada") ? c["parteRelacionada"] : "No") + "</relacionadas>");
                    sb.AppendLine("      <regularizacionActivos>2</regularizacionActivos>");
                    sb.AppendLine("    </detalleInversiones>");
                }
                sb.AppendLine("  </inversiones>");
            }

            var catD = registros.Where(r => r.categoria == "D").ToList();
            if (catD.Count > 0)
            {
                sb.AppendLine("  <otrosBienes>");
                foreach (var it in catD)
                {
                    var c = it.campos ?? new Dictionary<string, string>();
                    string tipoBStr = c.ContainsKey("tipoBien") ? c["tipoBien"] : "";
                    string tipoB = tipoBStr.IndexOf("Inventario", StringComparison.OrdinalIgnoreCase) >= 0 ? "2" : (tipoBStr.IndexOf("biológico", StringComparison.OrdinalIgnoreCase) >= 0 ? "3" : (tipoBStr.IndexOf("Muebles", StringComparison.OrdinalIgnoreCase) >= 0 ? "4" : (tipoBStr.IndexOf("productoras", StringComparison.OrdinalIgnoreCase) >= 0 ? "5" : (tipoBStr.IndexOf("curso", StringComparison.OrdinalIgnoreCase) >= 0 ? "6" : "1"))));
                    string ubicacionVal = c.ContainsKey("ubicacion") ? c["ubicacion"] : "";
                    string ubicacion = (ubicacionVal.IndexOf("Exterior", StringComparison.OrdinalIgnoreCase) >= 0 || ubicacionVal.StartsWith("EXT", StringComparison.OrdinalIgnoreCase)) ? "EXT" : "ECU";
                    string pais = CodPais(c.ContainsKey("pais") ? c["pais"] : "Ecuador");
                    sb.AppendLine("    <detalleOtrosBienes>");
                    sb.AppendLine("      <tipoBien>" + tipoB + "</tipoBien>");
                    sb.AppendLine("      <ubicacion>" + ubicacion + "</ubicacion>");
                    sb.AppendLine("      <pais>" + pais + "</pais>");
                    sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "      <valorTotal>{0:0.00}</valorTotal>", it.valor));
                    sb.AppendLine("      <regularizacionActivos>2</regularizacionActivos>");
                    sb.AppendLine("    </detalleOtrosBienes>");
                }
                sb.AppendLine("  </otrosBienes>");
            }

            var catE = registros.Where(r => r.categoria == "E").ToList();
            if (catE.Count > 0)
            {
                sb.AppendLine("  <vehiculos>");
                foreach (var it in catE)
                {
                    var c = it.campos ?? new Dictionary<string, string>();
                    string tipoVStr = c.ContainsKey("tipoVehiculo") ? c["tipoVehiculo"] : "";
                    string tipoV = tipoVStr.IndexOf("Nave", StringComparison.OrdinalIgnoreCase) >= 0 ? "2" : (tipoVStr.IndexOf("Aeronave", StringComparison.OrdinalIgnoreCase) >= 0 ? "3" : "1");
                    string ubicacionVal = c.ContainsKey("ubicacion") ? c["ubicacion"] : "";
                    string ubicacion = (ubicacionVal.IndexOf("Exterior", StringComparison.OrdinalIgnoreCase) >= 0 || ubicacionVal.StartsWith("EXT", StringComparison.OrdinalIgnoreCase)) ? "EXT" : "ECU";
                    string pais = CodPais(c.ContainsKey("pais") ? c["pais"] : "Ecuador");
                    string placa = c.ContainsKey("registro") && !string.IsNullOrWhiteSpace(c["registro"]) ? c["registro"] : "S/P";
                    sb.AppendLine("    <detalleVehiculos>");
                    sb.AppendLine("      <tipoVehiculo>" + tipoV + "</tipoVehiculo>");
                    sb.AppendLine("      <placa>" + Esc(placa) + "</placa>");
                    sb.AppendLine("      <ubicacion>" + ubicacion + "</ubicacion>");
                    sb.AppendLine("      <pais>" + pais + "</pais>");
                    sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "      <valor>{0:0.00}</valor>", it.valor));
                    sb.AppendLine("      <regularizacionActivos>2</regularizacionActivos>");
                    sb.AppendLine("    </detalleVehiculos>");
                }
                sb.AppendLine("  </vehiculos>");
            }

            var catG = registros.Where(r => r.categoria == "G").ToList();
            if (catG.Count > 0)
            {
                sb.AppendLine("  <bienesInmuebles>");
                foreach (var it in catG)
                {
                    var c = it.campos ?? new Dictionary<string, string>();
                    string tipoIStr = c.ContainsKey("tipoInmueble") ? c["tipoInmueble"] : "";
                    string tipoI = "1";
                    if (tipoIStr.IndexOf("Departamento", StringComparison.OrdinalIgnoreCase) >= 0) tipoI = "2";
                    else if (tipoIStr.IndexOf("Terreno", StringComparison.OrdinalIgnoreCase) >= 0) tipoI = "3";
                    else if (tipoIStr.IndexOf("Oficina", StringComparison.OrdinalIgnoreCase) >= 0) tipoI = "4";
                    else if (tipoIStr.IndexOf("comercial", StringComparison.OrdinalIgnoreCase) >= 0) tipoI = "5";
                    else if (tipoIStr.IndexOf("bodega", StringComparison.OrdinalIgnoreCase) >= 0 || tipoIStr.IndexOf("Almacenera", StringComparison.OrdinalIgnoreCase) >= 0) tipoI = "6";
                    else if (tipoIStr.IndexOf("rural", StringComparison.OrdinalIgnoreCase) >= 0) tipoI = "7";
                    else if (tipoIStr.IndexOf("Otro", StringComparison.OrdinalIgnoreCase) >= 0) tipoI = "9";

                    string ubicacionVal = c.ContainsKey("ubicacion") ? c["ubicacion"] : "";
                    string ubicacion = (ubicacionVal.IndexOf("Exterior", StringComparison.OrdinalIgnoreCase) >= 0 || ubicacionVal.StartsWith("EXT", StringComparison.OrdinalIgnoreCase)) ? "EXT" : "ECU";
                    string pais = CodPais(c.ContainsKey("pais") ? c["pais"] : "Ecuador");
                    string fechaInsc = c.ContainsKey("fechaInscripcion") && !string.IsNullOrWhiteSpace(c["fechaInscripcion"]) ? c["fechaInscripcion"] : "01/01/" + anio;
                    if (fechaInsc.Contains("-"))
                    {
                        var parts = fechaInsc.Split('-');
                        if (parts.Length == 3) fechaInsc = parts[2] + "/" + parts[1] + "/" + parts[0];
                    }
                    string claveCat = c.ContainsKey("claveCatastral") && !string.IsNullOrWhiteSpace(c["claveCatastral"]) ? c["claveCatastral"] : "S/C";

                    sb.AppendLine("    <detalleBienesInmuebles>");
                    sb.AppendLine("      <tipoInmueble>" + tipoI + "</tipoInmueble>");
                    sb.AppendLine("      <ubicacion>" + ubicacion + "</ubicacion>");
                    sb.AppendLine("      <codPais>" + pais + "</codPais>");
                    if (ubicacion == "ECU" && c.ContainsKey("provincia") && !string.IsNullOrWhiteSpace(c["provincia"]))
                        sb.AppendLine("      <provincia>" + Esc(CodProvincia(c["provincia"])) + "</provincia>");
                    if (ubicacion == "ECU" && c.ContainsKey("canton") && !string.IsNullOrWhiteSpace(c["canton"]))
                        sb.AppendLine("      <canton>" + Esc(c["canton"]) + "</canton>");
                    sb.AppendLine("      <fechaInscripcion>" + Esc(fechaInsc) + "</fechaInscripcion>");
                    sb.AppendLine("      <claveCat>" + Esc(claveCat) + "</claveCat>");
                    sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "      <valor>{0:0.00}</valor>", it.valor));
                    sb.AppendLine("      <regularizacionActivos>2</regularizacionActivos>");
                    sb.AppendLine("    </detalleBienesInmuebles>");
                }
                sb.AppendLine("  </bienesInmuebles>");
            }

            var catI = registros.Where(r => r.categoria == "I").ToList();
            if (catI.Count > 0)
            {
                sb.AppendLine("  <pasivo>");
                foreach (var it in catI)
                {
                    var c = it.campos ?? new Dictionary<string, string>();
                    string tipoAcreedor = c.ContainsKey("tipoAcreedor") ? c["tipoAcreedor"] : "";
                    string tipoA = "CRE";
                    if (tipoAcreedor.IndexOf("IFI", StringComparison.OrdinalIgnoreCase) >= 0 || tipoAcreedor.IndexOf("financiera", StringComparison.OrdinalIgnoreCase) >= 0) tipoA = "IFI";
                    else if (tipoAcreedor.IndexOf("IES", StringComparison.OrdinalIgnoreCase) >= 0 || tipoAcreedor.IndexOf("IESS", StringComparison.OrdinalIgnoreCase) >= 0 || tipoAcreedor.IndexOf("BIESS", StringComparison.OrdinalIgnoreCase) >= 0) tipoA = "IES";
                    else if (tipoAcreedor.IndexOf("OTR", StringComparison.OrdinalIgnoreCase) >= 0 || tipoAcreedor.IndexOf("Otro", StringComparison.OrdinalIgnoreCase) >= 0) tipoA = "OTR";
                    else if (tipoAcreedor.IndexOf("CRE", StringComparison.OrdinalIgnoreCase) >= 0 || tipoAcreedor.IndexOf("mutuo", StringComparison.OrdinalIgnoreCase) >= 0) tipoA = "CRE";
                    string domVal = c.ContainsKey("domicilio") ? c["domicilio"] : "";
                    string ubicacion = (domVal.IndexOf("Exterior", StringComparison.OrdinalIgnoreCase) >= 0 || domVal.StartsWith("EXT", StringComparison.OrdinalIgnoreCase)) ? "EXT" : "ECU";
                    string pais = CodPais(c.ContainsKey("pais") ? c["pais"] : "Ecuador");
                    string nombreA = c.ContainsKey("nombreAcreedor") ? c["nombreAcreedor"] : "ACREEDOR";
                    string ident = c.ContainsKey("identificacion") ? c["identificacion"] : "9999999999";
                    sb.AppendLine("    <detallePasivo>");
                    sb.AppendLine("      <tipoAcreedor>" + tipoA + "</tipoAcreedor>");
                    sb.AppendLine("      <domicilioAcreedor>" + ubicacion + "</domicilioAcreedor>");
                    sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "      <valorDeuda>{0:0.00}</valorDeuda>", it.valor));
                    sb.AppendLine("      <paisAcreedor>" + pais + "</paisAcreedor>");
                    sb.AppendLine("      <nombreAcreedor>" + Esc(nombreA) + "</nombreAcreedor>");
                    sb.AppendLine("      <tipoIdentificacionAcreedor>" + TipoIdent(c.ContainsKey("tipoIdentificacion") ? c["tipoIdentificacion"] : "Cédula") + "</tipoIdentificacionAcreedor>");
                    sb.AppendLine("      <numeroIdentificacionAcreedor>" + Esc(ident) + "</numeroIdentificacionAcreedor>");
                    if (c.ContainsKey("registroBancoCentral") && !string.IsNullOrWhiteSpace(c["registroBancoCentral"]))
                        sb.AppendLine("      <numeroRegistroBancoCentral>" + Esc(c["registroBancoCentral"]) + "</numeroRegistroBancoCentral>");
                    sb.AppendLine("      <partesRelacionadas>" + Rel(c.ContainsKey("parteRelacionada") ? c["parteRelacionada"] : "No") + "</partesRelacionadas>");
                    sb.AppendLine("    </detallePasivo>");
                }
                sb.AppendLine("  </pasivo>");
            }

            var catH = registros.Where(r => r.categoria == "H").ToList();
            if (catH.Count > 0)
            {
                sb.AppendLine("  <otrosActivos>");
                foreach (var it in catH)
                {
                    var c = it.campos ?? new Dictionary<string, string>();
                    string ubicacionVal = c.ContainsKey("ubicacion") ? c["ubicacion"] : "";
                    string ubicacion = (ubicacionVal.IndexOf("Exterior", StringComparison.OrdinalIgnoreCase) >= 0 || ubicacionVal.StartsWith("EXT", StringComparison.OrdinalIgnoreCase)) ? "EXT" : "ECU";
                    string pais = CodPais(c.ContainsKey("pais") ? c["pais"] : "Ecuador");
                    string desc = c.ContainsKey("descripcion") && !string.IsNullOrWhiteSpace(c["descripcion"]) ? c["descripcion"] : "OTRO ACTIVO";
                    sb.AppendLine("    <detalleOtrosActivos>");
                    sb.AppendLine("      <ubicacion>" + ubicacion + "</ubicacion>");
                    sb.AppendLine("      <pais>" + pais + "</pais>");
                    sb.AppendLine("      <descripcion>" + Esc(desc) + "</descripcion>");
                    sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "      <valorTotal>{0:0.00}</valorTotal>", it.valor));
                    sb.AppendLine("      <regularizacionActivos>2</regularizacionActivos>");
                    sb.AppendLine("    </detalleOtrosActivos>");
                }
                sb.AppendLine("  </otrosActivos>");
            }

            var catF = registros.Where(r => r.categoria == "F").ToList();
            if (catF.Count > 0)
            {
                sb.AppendLine("  <derechos>");
                foreach (var it in catF)
                {
                    var c = it.campos ?? new Dictionary<string, string>();
                    string tipoDStr = c.ContainsKey("tipoDerecho") ? c["tipoDerecho"] : "";
                    string tipoD = "1";
                    if (tipoDStr.IndexOf("Uso", StringComparison.OrdinalIgnoreCase) >= 0) tipoD = "2";
                    else if (tipoDStr.IndexOf("Habitación", StringComparison.OrdinalIgnoreCase) >= 0 || tipoDStr.IndexOf("Habitacion", StringComparison.OrdinalIgnoreCase) >= 0) tipoD = "3";
                    else if (tipoDStr.IndexOf("intelectual", StringComparison.OrdinalIgnoreCase) >= 0) tipoD = "4";
                    else if (tipoDStr.IndexOf("Plusvalía", StringComparison.OrdinalIgnoreCase) >= 0 || tipoDStr.IndexOf("goodwill", StringComparison.OrdinalIgnoreCase) >= 0) tipoD = "5";
                    else if (tipoDStr.IndexOf("patentes", StringComparison.OrdinalIgnoreCase) >= 0) tipoD = "6";
                    else if (tipoDStr.IndexOf("concesión", StringComparison.OrdinalIgnoreCase) >= 0 || tipoDStr.IndexOf("concesion", StringComparison.OrdinalIgnoreCase) >= 0) tipoD = "7";
                    else if (tipoDStr.IndexOf("Otros", StringComparison.OrdinalIgnoreCase) >= 0) tipoD = "8";

                    string ubicacionVal = c.ContainsKey("ubicacion") ? c["ubicacion"] : "";
                    string ubicacion = (ubicacionVal.IndexOf("Exterior", StringComparison.OrdinalIgnoreCase) >= 0 || ubicacionVal.StartsWith("EXT", StringComparison.OrdinalIgnoreCase)) ? "EXT" : "ECU";
                    string pais = CodPais(c.ContainsKey("pais") ? c["pais"] : "Ecuador");
                    sb.AppendLine("    <detalleDerechos>");
                    sb.AppendLine("      <tipoDerecho>" + tipoD + "</tipoDerecho>");
                    sb.AppendLine("      <ubicacion>" + ubicacion + "</ubicacion>");
                    sb.AppendLine("      <pais>" + pais + "</pais>");
                    sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "      <valor>{0:0.00}</valor>", it.valor));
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

        private static string TipoIdent(string text)
        {
            if (text == "RUC") return "R";
            if (text == "Pasaporte") return "P";
            if (text == "Identificación del exterior") return "E";
            return "C";
        }

        private static string CodProvincia(string prov)
        {
            if (string.IsNullOrWhiteSpace(prov)) return "17";
            string p = prov.Trim().ToUpperInvariant();
            if (p.Contains("AZUAY")) return "01";
            if (p.Contains("BOLIVAR") || p.Contains("BOLÍVAR")) return "02";
            if (p.Contains("CAÑAR") || p.Contains("CANAR")) return "03";
            if (p.Contains("CARCHI")) return "04";
            if (p.Contains("COTOPAXI")) return "05";
            if (p.Contains("CHIMBORAZO")) return "06";
            if (p.Contains("ORO")) return "07";
            if (p.Contains("ESMERALDAS")) return "08";
            if (p.Contains("GUAYAS")) return "09";
            if (p.Contains("IMBABURA")) return "10";
            if (p.Contains("LOJA")) return "11";
            if (p.Contains("RIOS") || p.Contains("RÍOS")) return "12";
            if (p.Contains("MANABI") || p.Contains("MANABÍ")) return "13";
            if (p.Contains("MORONA")) return "14";
            if (p.Contains("NAPO")) return "15";
            if (p.Contains("PASTAZA")) return "16";
            if (p.Contains("PICHINCHA")) return "17";
            if (p.Contains("TUNGURAHUA")) return "18";
            if (p.Contains("ZAMORA")) return "19";
            if (p.Contains("GALAPAGOS") || p.Contains("GALÁPAGOS")) return "20";
            if (p.Contains("SUCUMBIOS") || p.Contains("SUCUMBÍOS")) return "21";
            if (p.Contains("ORELLANA")) return "22";
            if (p.Contains("SANTO DOMINGO")) return "23";
            if (p.Contains("SANTA ELENA")) return "24";
            int num;
            if (int.TryParse(p, out num)) return p.PadLeft(2, '0');
            return "17";
        }

        private static string CodPais(string pais)
        {
            string p = (pais ?? "").Trim().ToUpperInvariant();
            if (p.Contains("COLOMBIA")) return "105";
            if (p.Contains("PERU") || p.Contains("PERÚ")) return "110";
            if (p.Contains("CHILE")) return "102";
            if (p.Contains("ARGENTINA")) return "103";
            if (p.Contains("ESTADOS UNIDOS") || p.Contains("EEUU") || p.Contains("USA")) return "382";
            if (p.Contains("ESPAÑA") || p.Contains("ESPANA")) return "108";
            if (p.Contains("PANAMA") || p.Contains("PANAMÁ")) return "126";
            if (p.Contains("MEXICO") || p.Contains("MÉXICO")) return "124";
            if (p.Contains("ALEMANIA")) return "101";
            if (p.Contains("BRASIL")) return "107";
            if (p.Contains("BOLIVIA")) return "106";
            if (p.Contains("CANADA") || p.Contains("CANADÁ")) return "108";
            if (p.Contains("ITALIA")) return "122";
            if (p.Contains("SUIZA")) return "131";
            if (p.Contains("URUGUAY")) return "132";
            if (p.Contains("VENEZUELA")) return "133";
            if (p.Contains("COSTA RICA")) return "112";
            if (p.Contains("FRANCIA")) return "119";
            if (p.Contains("REINO UNIDO")) return "130";
            if (p.Contains("OTRO")) return "534";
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
                    if (catUpper == "G")
                    {
                        if (item.campos.ContainsKey("claveCatastral") && !string.IsNullOrWhiteSpace(item.campos["claveCatastral"]))
                            return item.campos["claveCatastral"].Trim().ToUpperInvariant();
                    }
                    else if (catUpper == "E")
                    {
                        if (item.campos.ContainsKey("registro") && !string.IsNullOrWhiteSpace(item.campos["registro"]))
                            return item.campos["registro"].Trim().ToUpperInvariant();
                    }
                    else if (catUpper == "D")
                    {
                        if (item.campos.ContainsKey("tipoBien") && !string.IsNullOrWhiteSpace(item.campos["tipoBien"]))
                            return item.campos["tipoBien"].Trim().ToUpperInvariant();
                    }
                }
                string fallback = (item.resumen ?? item.titulo ?? "").Trim().ToUpperInvariant();
                return string.IsNullOrWhiteSpace(fallback) ? item.id : fallback;
            };

            Func<AnexoPatrimonialRegistro, string> extraerDescripcion = (item) =>
            {
                if (item.campos != null)
                {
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
                res.InmueblesConfirmado = recJ.campos.ContainsKey("analisis_inmuebles_confirmado") && recJ.campos["analisis_inmuebles_confirmado"] == "1";
                res.VehiculosConfirmado = recJ.campos.ContainsKey("analisis_vehiculos_confirmado") && recJ.campos["analisis_vehiculos_confirmado"] == "1";
                res.MueblesConfirmado = recJ.campos.ContainsKey("analisis_muebles_confirmado") && recJ.campos["analisis_muebles_confirmado"] == "1";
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

            recJ.campos["analisis_inmuebles_confirmado"] = estado.InmueblesConfirmado ? "1" : "0";
            recJ.campos["analisis_vehiculos_confirmado"] = estado.VehiculosConfirmado ? "1" : "0";
            recJ.campos["analisis_muebles_confirmado"] = estado.MueblesConfirmado ? "1" : "0";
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
        public bool InmueblesConfirmado { get; set; }
        public bool VehiculosConfirmado { get; set; }
        public bool MueblesConfirmado { get; set; }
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
            get { return InmueblesConfirmado && VehiculosConfirmado && MueblesConfirmado && VariacionValida; }
        }

        public bool PuedeFinalizar
        {
            get { return ArchivoGenerado || (AnalisisConfirmado && ArchivoGenerado); }
        }
    }
}
