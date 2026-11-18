using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Web.Script.Serialization;
using System.Xml.Linq;

namespace AspxMvc.GestionTributaria
{
    [Serializable]
    public sealed class RdepCabecera
    {
        public string numRuc { get; set; }
        public int anio { get; set; }
        public string tipoEmpleador { get; set; }
        public string enteSegSocial { get; set; }
        public decimal sbu { get; set; }
        public bool anticipada { get; set; }

        public RdepCabecera()
        {
            numRuc = string.Empty;
            anio = DateTime.Now.Year;
            tipoEmpleador = "PRIVADO_MIXTO";
            enteSegSocial = "IESS";
            sbu = anio >= 2026 ? 482.00m : (anio == 2025 ? 470.00m : (anio == 2024 ? 460.00m : 450.00m));
            anticipada = false;
        }
    }

    [Serializable]
    public sealed class RdepEmpleado
    {
        public string benGalpg { get; set; }
        public string enfcatastro { get; set; }
        public int numCargRebGastPers { get; set; }
        public string tipIdRet { get; set; }
        public string idRet { get; set; }
        public string apellidoTrab { get; set; }
        public string nombreTrab { get; set; }
        public string estab { get; set; }
        public string residenciaTrab { get; set; }
        public string paisResidencia { get; set; }
        public string aplicaConvenio { get; set; }
        public string tipoTrabajDiscap { get; set; }
        public int porcentajeDiscap { get; set; }
        public string tipIdDiscap { get; set; }
        public string idDiscap { get; set; }

        public RdepEmpleado()
        {
            benGalpg = "NO";
            enfcatastro = "NO";
            numCargRebGastPers = 0;
            tipIdRet = "C";
            idRet = string.Empty;
            apellidoTrab = string.Empty;
            nombreTrab = string.Empty;
            estab = "001";
            residenciaTrab = "01";
            paisResidencia = "593";
            aplicaConvenio = "NA";
            tipoTrabajDiscap = "01";
            porcentajeDiscap = 0;
            tipIdDiscap = "N";
            idDiscap = "999";
        }
    }

    [Serializable]
    public sealed class RdepRegistro
    {
        public string id { get; set; }
        public RdepEmpleado empleado { get; set; }

        // Ingresos gravados
        public decimal suelSal { get; set; }
        public decimal sobSuelComRemu { get; set; }
        public decimal partUtil { get; set; }
        public decimal intGrabGen { get; set; }
        public decimal impRentEmpl { get; set; }
        public decimal ingGravConEsteEmpl { get; set; }
        public int sisSalNet { get; set; }

        // Ingresos exentos y beneficios de ley
        public decimal decimTer { get; set; }
        public decimal decimCuar { get; set; }
        public decimal fondoReserva { get; set; }
        public decimal salarioDigno { get; set; }
        public decimal otrosIngRenGrav { get; set; }

        // Aportes y deducciones
        public decimal apoPerIess { get; set; }
        public decimal aporPerIessConOtrosEmpls { get; set; }
        public decimal deducVivienda { get; set; }
        public decimal deducSalud { get; set; }
        public decimal deducEducartcult { get; set; }
        public decimal deducAliement { get; set; }
        public decimal deducVestim { get; set; }
        public decimal deduccionTurismo { get; set; }

        // Exoneraciones, base y retenciones
        public decimal exoDiscap { get; set; }
        public decimal exoTerEd { get; set; }
        public decimal basImp { get; set; }
        public decimal impRentCaus { get; set; }
        public decimal rebajaGastosPersonales { get; set; }
        public decimal impuestoRentaRebajaGastosPersonales { get; set; }
        public decimal valRetAsuOtrosEmpls { get; set; }
        public decimal valImpAsuEsteEmpl { get; set; }
        public decimal valRet { get; set; }

        // Campos auxiliares de captura manual asistida
        public string regionDecimoCuarto { get; set; }
        public int diasTrabajadosDecimoCuarto { get; set; }
        public int mesesTrabajadosDecimoTercero { get; set; }
        public int diasTrabajadosDecimoTercero { get; set; }
        public string notasAuditoria { get; set; }

        public RdepRegistro()
        {
            id = Guid.NewGuid().ToString("N");
            empleado = new RdepEmpleado();
            sisSalNet = 1;
            regionDecimoCuarto = "SIERRA_AMAZONICA";
            diasTrabajadosDecimoCuarto = 360;
            mesesTrabajadosDecimoTercero = 12;
            diasTrabajadosDecimoTercero = 360;
            notasAuditoria = string.Empty;
        }
    }

    public static class RdepStore
    {
        private const string NombreConexion = "DB_9AE444_facturacionAvConnectionString";
        private const string NombreTabla = "dbo.GTRDEPDETALLE";

        private static JavaScriptSerializer CrearSerializador()
        {
            return new JavaScriptSerializer { MaxJsonLength = int.MaxValue, RecursionLimit = 64 };
        }

        private static SqlConnection CrearConexion()
        {
            string cadena = ConfigurationManager.ConnectionStrings[NombreConexion]?.ConnectionString;
            if (string.IsNullOrWhiteSpace(cadena))
                throw new InvalidOperationException("No se encontró la cadena de conexión '" + NombreConexion + "'.");
            return new SqlConnection(cadena);
        }

        public static bool EsRdep(int idServicio, string descripcion = null)
        {
            if (idServicio == 53)
                return true;

            if (!string.IsNullOrWhiteSpace(descripcion))
            {
                string desc = descripcion.ToUpperInvariant();
                if (desc.Contains("RELACION DEPENDENCIA") || desc.Contains("RELACIÓN DEPENDENCIA") || desc.Contains("RDEP"))
                    return true;
            }

            return false;
        }

        public static bool AsegurarTabla(out string error)
        {
            error = string.Empty;
            try
            {
                using (SqlConnection conexion = CrearConexion())
                {
                    conexion.Open();
                    string sqlCheck = @"
IF OBJECT_ID('" + NombreTabla + @"', 'U') IS NULL
BEGIN
    CREATE TABLE " + NombreTabla + @" (
        IdDetalle INT IDENTITY(1,1) PRIMARY KEY,
        IdClienteServicio INT NOT NULL,
        RegistroUid NVARCHAR(50) NOT NULL,
        TipoRegistro NVARCHAR(20) NOT NULL DEFAULT('EMPLEADO'),
        Identificacion NVARCHAR(20) NULL,
        NombresTrabajador NVARCHAR(250) NULL,
        DatosJson NVARCHAR(MAX) NOT NULL,
        Orden INT NOT NULL DEFAULT(0),
        Estado CHAR(1) NOT NULL DEFAULT('A'),
        FechaRegistro DATETIME NOT NULL DEFAULT(GETDATE()),
        IdUsuario INT NOT NULL DEFAULT(0)
    );
    CREATE INDEX IX_GTRDEPDETALLE_Serv ON " + NombreTabla + @"(IdClienteServicio, TipoRegistro, Estado);
END";
                    using (SqlCommand cmd = new SqlCommand(sqlCheck, conexion))
                    {
                        cmd.ExecuteNonQuery();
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

        public static bool Cargar(int idClienteServicio, out RdepCabecera cabecera, out List<RdepRegistro> empleados, out string error)
        {
            return Cargar(idClienteServicio, out cabecera, out empleados, out error, true);
        }

        internal static bool CargarExistente(int idClienteServicio, out RdepCabecera cabecera, out List<RdepRegistro> empleados, out string error)
        {
            return Cargar(idClienteServicio, out cabecera, out empleados, out error, false);
        }

        private static bool Cargar(int idClienteServicio, out RdepCabecera cabecera, out List<RdepRegistro> empleados, out string error, bool asegurarTabla)
        {
            cabecera = new RdepCabecera();
            empleados = new List<RdepRegistro>();
            error = string.Empty;

            if (idClienteServicio <= 0)
                return true;

            if (asegurarTabla && !AsegurarTabla(out error))
                return false;

            try
            {
                JavaScriptSerializer serializer = CrearSerializador();

                using (SqlConnection conexion = CrearConexion())
                {
                    conexion.Open();
                    // Obtener año fiscal de la venta original como fuente de verdad
                    if (idClienteServicio > 0)
                    {
                        using (SqlCommand cmdVenta = new SqlCommand("SELECT anio FROM dbo.GTCLIENTESSERVICIOS WHERE sec = @id", conexion))
                        {
                            cmdVenta.Parameters.Add("@id", SqlDbType.Int).Value = idClienteServicio;
                            object valAnio = cmdVenta.ExecuteScalar();
                            int anioVenta;
                            if (valAnio != null && int.TryParse(valAnio.ToString().Trim(), out anioVenta) && anioVenta > 0)
                            {
                                cabecera.anio = anioVenta;
                            }
                        }
                    }

                    using (SqlCommand cmd = new SqlCommand(
                        "SELECT TipoRegistro, DatosJson FROM " + NombreTabla +
                        " WHERE IdClienteServicio = @id AND Estado = 'A' ORDER BY Orden, IdDetalle", conexion))
                    {
                        cmd.Parameters.Add("@id", SqlDbType.Int).Value = idClienteServicio;
                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                string tipo = reader.GetString(0);
                                string json = reader.IsDBNull(1) ? string.Empty : reader.GetString(1);
                                if (string.IsNullOrWhiteSpace(json)) continue;

                                if (string.Equals(tipo, "CABECERA", StringComparison.OrdinalIgnoreCase))
                                {
                                    try
                                    {
                                        var c = serializer.Deserialize<RdepCabecera>(json);
                                        if (c != null)
                                        {
                                            int anioOrig = cabecera.anio;
                                            cabecera = c;
                                            if (anioOrig > 0)
                                                cabecera.anio = anioOrig;
                                        }
                                    }
                                    catch { }
                                }
                                else
                                {
                                    try
                                    {
                                        var emp = serializer.Deserialize<RdepRegistro>(json);
                                        if (emp != null) empleados.Add(emp);
                                    }
                                    catch { }
                                }
                            }
                        }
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

        public static bool Guardar(int idClienteServicio, int idUsuario, RdepCabecera cabecera, List<RdepRegistro> empleados, out string error)
        {
            error = string.Empty;
            if (idClienteServicio <= 0)
            {
                error = "Identificador de servicio no válido.";
                return false;
            }

            if (!AsegurarTabla(out error))
                return false;

            JavaScriptSerializer serializer = CrearSerializador();

            try
            {
                using (SqlConnection conexion = CrearConexion())
                {
                    conexion.Open();
                    using (SqlTransaction tx = conexion.BeginTransaction())
                    {
                        using (SqlCommand cmdDel = new SqlCommand(
                            "DELETE FROM " + NombreTabla + " WHERE IdClienteServicio = @id", conexion, tx))
                        {
                            cmdDel.Parameters.Add("@id", SqlDbType.Int).Value = idClienteServicio;
                            cmdDel.ExecuteNonQuery();
                        }

                        // Guardar cabecera
                        if (cabecera != null)
                        {
                            using (SqlCommand cmdCab = new SqlCommand(
                                "INSERT INTO " + NombreTabla +
                                " (IdClienteServicio, RegistroUid, TipoRegistro, Identificacion, NombresTrabajador, DatosJson, Orden, Estado, FechaRegistro, IdUsuario) " +
                                "VALUES (@id, 'CABECERA', 'CABECERA', @ruc, 'CABECERA RDEP', @json, 0, 'A', GETDATE(), @usr)", conexion, tx))
                            {
                                cmdCab.Parameters.Add("@id", SqlDbType.Int).Value = idClienteServicio;
                                cmdCab.Parameters.Add("@ruc", SqlDbType.NVarChar, 20).Value = cabecera.numRuc ?? "";
                                cmdCab.Parameters.Add("@json", SqlDbType.NVarChar, -1).Value = serializer.Serialize(cabecera);
                                cmdCab.Parameters.Add("@usr", SqlDbType.Int).Value = idUsuario;
                                cmdCab.ExecuteNonQuery();
                            }
                        }

                        // Guardar empleados
                        if (empleados != null)
                        {
                            int orden = 1;
                            foreach (var emp in empleados)
                            {
                                using (SqlCommand cmdEmp = new SqlCommand(
                                    "INSERT INTO " + NombreTabla +
                                    " (IdClienteServicio, RegistroUid, TipoRegistro, Identificacion, NombresTrabajador, DatosJson, Orden, Estado, FechaRegistro, IdUsuario) " +
                                    "VALUES (@id, @uid, 'EMPLEADO', @ident, @nombres, @json, @orden, 'A', GETDATE(), @usr)", conexion, tx))
                                {
                                    string nomComp = ((emp.empleado?.apellidoTrab ?? "") + " " + (emp.empleado?.nombreTrab ?? "")).Trim();
                                    cmdEmp.Parameters.Add("@id", SqlDbType.Int).Value = idClienteServicio;
                                    cmdEmp.Parameters.Add("@uid", SqlDbType.NVarChar, 50).Value = emp.id ?? Guid.NewGuid().ToString("N");
                                    cmdEmp.Parameters.Add("@ident", SqlDbType.NVarChar, 20).Value = emp.empleado?.idRet ?? "";
                                    cmdEmp.Parameters.Add("@nombres", SqlDbType.NVarChar, 250).Value = nomComp.Length > 250 ? nomComp.Substring(0, 250) : nomComp;
                                    cmdEmp.Parameters.Add("@json", SqlDbType.NVarChar, -1).Value = serializer.Serialize(emp);
                                    cmdEmp.Parameters.Add("@orden", SqlDbType.Int).Value = orden++;
                                    cmdEmp.Parameters.Add("@usr", SqlDbType.Int).Value = idUsuario;
                                    cmdEmp.ExecuteNonQuery();
                                }
                            }
                        }

                        Cliente360ActividadService.RegistrarVenta(tx.Connection, tx, idClienteServicio, idUsuario, "RDEP guardado"); tx.Commit();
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

        // ==========================================
        // CÁLCULOS AUTOMÁTICOS ASISTIDOS
        // ==========================================

        public static decimal CalcularDecimoTercero(decimal baseRemunerativaAnual, int mesesTrabajados, int diasTrabajados, out string desglose)
        {
            if (mesesTrabajados <= 0 && diasTrabajados <= 0)
            {
                desglose = "0 meses/días registrados.";
                return 0m;
            }

            decimal decimo = 0m;
            if (diasTrabajados > 0 && diasTrabajados < 360)
            {
                decimo = Math.Round((baseRemunerativaAnual / 360m) * diasTrabajados, 2);
                desglose = string.Format(CultureInfo.InvariantCulture,
                    "Cálculo proporcional: (${0:F2} base / 360 días) * {1} días = ${2:F2}",
                    baseRemunerativaAnual, diasTrabajados, decimo);
            }
            else
            {
                int m = Math.Min(12, Math.Max(1, mesesTrabajados));
                decimo = Math.Round((baseRemunerativaAnual / 12m) * ((decimal)m / 12m), 2);
                desglose = string.Format(CultureInfo.InvariantCulture,
                    "Cálculo estándar: (${0:F2} base / 12 meses) * ({1}/12) = ${2:F2}",
                    baseRemunerativaAnual, m, decimo);
            }

            return decimo;
        }

        public static decimal CalcularDecimoCuarto(string region, decimal sbu, int diasTrabajados, out string desglose)
        {
            if (sbu <= 0) sbu = 482m;
            int dias = Math.Min(360, Math.Max(0, diasTrabajados));
            decimal valor = Math.Round((sbu / 360m) * dias, 2);

            string nombreRegion = string.Equals(region, "COSTA_INSULAR", StringComparison.OrdinalIgnoreCase)
                ? "Costa / Insular (01/mar a 28-29/feb)"
                : "Sierra / Amazónica (01/ago a 31/jul)";

            desglose = string.Format(CultureInfo.InvariantCulture,
                "Región {0} | SBU ${1:F2} | {2} días laborados: (${1:F2} / 360) * {2} = ${3:F2}",
                nombreRegion, sbu, dias, valor);

            return valor;
        }

        public static decimal CalcularAporteIess(decimal ingresosGravados)
        {
            return Math.Round(Math.Max(0m, ingresosGravados) * 0.0945m, 2);
        }

        public static decimal CalcularImpuestoRenta(int anio, decimal baseImponible)
        {
            if (baseImponible <= 0) return 0m;

            if (anio >= 2025)
            {
                if (baseImponible <= 12081m) return 0m;
                if (baseImponible <= 15387m) return Math.Round((baseImponible - 12081m) * 0.05m, 2);
                if (baseImponible <= 19978m) return Math.Round(165m + (baseImponible - 15387m) * 0.10m, 2);
                if (baseImponible <= 26422m) return Math.Round(624m + (baseImponible - 19978m) * 0.12m, 2);
                if (baseImponible <= 34770m) return Math.Round(1398m + (baseImponible - 26422m) * 0.15m, 2);
                if (baseImponible <= 46089m) return Math.Round(2650m + (baseImponible - 34770m) * 0.20m, 2);
                if (baseImponible <= 61359m) return Math.Round(4914m + (baseImponible - 46089m) * 0.25m, 2);
                if (baseImponible <= 81817m) return Math.Round(8731m + (baseImponible - 61359m) * 0.30m, 2);
                if (baseImponible <= 108810m) return Math.Round(14869m + (baseImponible - 81817m) * 0.35m, 2);
                return Math.Round(24316m + (baseImponible - 108810m) * 0.37m, 2);
            }

            if (anio == 2024)
            {
                if (baseImponible <= 11902m) return 0m;
                if (baseImponible <= 15159m) return Math.Round((baseImponible - 11902m) * 0.05m, 2);
                if (baseImponible <= 19682m) return Math.Round(163m + (baseImponible - 15159m) * 0.10m, 2);
                if (baseImponible <= 26031m) return Math.Round(615m + (baseImponible - 19682m) * 0.12m, 2);
                if (baseImponible <= 34255m) return Math.Round(1377m + (baseImponible - 26031m) * 0.15m, 2);
                if (baseImponible <= 45407m) return Math.Round(2611m + (baseImponible - 34255m) * 0.20m, 2);
                if (baseImponible <= 60450m) return Math.Round(4841m + (baseImponible - 45407m) * 0.25m, 2);
                if (baseImponible <= 80605m) return Math.Round(8602m + (baseImponible - 60450m) * 0.30m, 2);
                if (baseImponible <= 107199m) return Math.Round(14648m + (baseImponible - 80605m) * 0.35m, 2);
                return Math.Round(23956m + (baseImponible - 107199m) * 0.37m, 2);
            }

            if (baseImponible <= 11722m) return 0m;
            if (baseImponible <= 14930m) return Math.Round((baseImponible - 11722m) * 0.05m, 2);
            if (baseImponible <= 19385m) return Math.Round(160m + (baseImponible - 14930m) * 0.10m, 2);
            if (baseImponible <= 25638m) return Math.Round(606m + (baseImponible - 19385m) * 0.12m, 2);
            if (baseImponible <= 33738m) return Math.Round(1356m + (baseImponible - 25638m) * 0.15m, 2);
            if (baseImponible <= 44721m) return Math.Round(2571m + (baseImponible - 33738m) * 0.20m, 2);
            if (baseImponible <= 59537m) return Math.Round(4768m + (baseImponible - 44721m) * 0.25m, 2);
            if (baseImponible <= 79388m) return Math.Round(8472m + (baseImponible - 59537m) * 0.30m, 2);
            if (baseImponible <= 105580m) return Math.Round(14427m + (baseImponible - 79388m) * 0.35m, 2);
            return Math.Round(23594m + (baseImponible - 105580m) * 0.37m, 2);
        }

        public static decimal CalcularRebajaGastosPersonales(int anio, int cargas, bool enfCatastrofica, decimal totalGastos)
        {
            if (totalGastos <= 0) return 0m;

            decimal cbf = 789.57m;
            int numCanastas = 7;
            if (enfCatastrofica || cargas >= 5)
                numCanastas = 20;
            else if (cargas == 4)
                numCanastas = 17;
            else if (cargas == 3)
                numCanastas = 14;
            else if (cargas == 2)
                numCanastas = 11;
            else if (cargas == 1)
                numCanastas = 9;
            else
                numCanastas = 7;

            decimal topeGastos = numCanastas * cbf;
            decimal baseRebaja = Math.Min(totalGastos, topeGastos);
            return Math.Round(baseRebaja * 0.18m, 2);
        }

        public static void RecalcularTotalesEmpleado(RdepRegistro reg, RdepCabecera cab)
        {
            if (reg == null) return;
            if (cab == null) cab = new RdepCabecera();

            reg.ingGravConEsteEmpl = Math.Round(reg.suelSal + reg.sobSuelComRemu + reg.partUtil + reg.impRentEmpl, 2);

            decimal materiaGravadaIess = Math.Round(reg.suelSal + reg.sobSuelComRemu, 2);
            if (reg.apoPerIess == 0m && materiaGravadaIess > 0m)
            {
                reg.apoPerIess = CalcularAporteIess(materiaGravadaIess);
            }

            if (reg.empleado.tipoTrabajDiscap == "02" || reg.empleado.tipoTrabajDiscap == "03")
            {
                decimal fraccionBasica = cab.anio >= 2025 ? 12081m : (cab.anio == 2024 ? 11902m : 11722m);
                decimal porcentajeTabla = 0m;
                int p = reg.empleado.porcentajeDiscap;
                if (p >= 85) porcentajeTabla = 1.00m;
                else if (p >= 75) porcentajeTabla = 0.80m;
                else if (p >= 50) porcentajeTabla = 0.70m;
                else if (p >= 30) porcentajeTabla = 0.60m;

                if (porcentajeTabla > 0 && reg.exoDiscap == 0m)
                {
                    reg.exoDiscap = Math.Round((2m * fraccionBasica) * porcentajeTabla, 2);
                }
            }

            decimal totalIngresos = reg.ingGravConEsteEmpl + reg.intGrabGen;
            decimal totalAportes = reg.apoPerIess + reg.aporPerIessConOtrosEmpls;
            decimal totalExoneraciones = reg.exoDiscap + reg.exoTerEd;

            reg.basImp = Math.Max(0m, Math.Round(totalIngresos - totalAportes - totalExoneraciones, 2));
            reg.impRentCaus = CalcularImpuestoRenta(cab.anio, reg.basImp);

            decimal totalGastos = reg.deducVivienda + reg.deducSalud + reg.deducEducartcult + reg.deducAliement + reg.deducVestim + reg.deduccionTurismo;
            reg.rebajaGastosPersonales = CalcularRebajaGastosPersonales(cab.anio, reg.empleado.numCargRebGastPers, reg.empleado.enfcatastro == "SI", totalGastos);

            reg.impuestoRentaRebajaGastosPersonales = Math.Max(0m, Math.Round(reg.impRentCaus - reg.rebajaGastosPersonales, 2));

            if (reg.valRet == 0m && reg.impuestoRentaRebajaGastosPersonales > 0m)
            {
                reg.valRet = Math.Max(0m, Math.Round(reg.impuestoRentaRebajaGastosPersonales - reg.valRetAsuOtrosEmpls, 2));
            }
        }

        public static bool ValidarCedula(string cedula)
        {
            if (string.IsNullOrWhiteSpace(cedula)) return false;
            cedula = cedula.Trim();
            if (cedula.Length != 10) return false;
            long val;
            if (!long.TryParse(cedula, out val)) return false;

            int prov;
            if (!int.TryParse(cedula.Substring(0, 2), out prov)) return false;
            if ((prov < 1 || prov > 24) && prov != 30) return false;

            int tercerDigito = cedula[2] - '0';
            if (tercerDigito >= 6) return false;

            int[] coeficientes = { 2, 1, 2, 1, 2, 1, 2, 1, 2 };
            int suma = 0;
            for (int i = 0; i < 9; i++)
            {
                int mult = (cedula[i] - '0') * coeficientes[i];
                if (mult >= 10) mult -= 9;
                suma += mult;
            }

            int digitoVerificador = (10 - (suma % 10)) % 10;
            return digitoVerificador == (cedula[9] - '0');
        }

        // ==========================================
        // VALIDACIONES ANTES DE GENERAR XML
        // ==========================================

        public static List<string> ValidarRdep(RdepCabecera cab, List<RdepRegistro> empleados)
        {
            List<string> errores = new List<string>();

            if (cab == null)
            {
                errores.Add("No se han definido los datos de cabecera del empleador.");
                return errores;
            }

            if (string.IsNullOrWhiteSpace(cab.numRuc) || cab.numRuc.Trim().Length != 13)
            {
                errores.Add("El RUC del empleador debe tener exactamente 13 dígitos numéricos.");
            }

            if (cab.anio < 2020 || cab.anio > DateTime.Now.Year + 1)
            {
                errores.Add(string.Format("El año fiscal {0} no es válido para generación RDEP.", cab.anio));
            }

            if (empleados == null || empleados.Count == 0)
            {
                errores.Add("Debe ingresar al menos un trabajador en la nómina para generar el archivo RDEP.");
                return errores;
            }

            for (int i = 0; i < empleados.Count; i++)
            {
                var emp = empleados[i];
                string refEmp = string.Format("Trabajador #{0} ({1} {2})", i + 1, emp.empleado?.apellidoTrab, emp.empleado?.nombreTrab).Trim();

                if (emp.empleado == null)
                {
                    errores.Add(string.Format("{0}: Datos de identificación no inicializados.", refEmp));
                    continue;
                }

                if (string.IsNullOrWhiteSpace(emp.empleado.idRet))
                {
                    errores.Add(string.Format("{0}: La cédula o documento de identificación es obligatorio.", refEmp));
                }
                else
                {
                    string idClean = emp.empleado.idRet.Trim();
                    if (emp.empleado.tipIdRet == "C")
                    {
                        if (idClean.Length != 10)
                        {
                            errores.Add(string.Format("{0}: La cédula '{1}' debe contener exactamente 10 dígitos.", refEmp, idClean));
                        }
                        else if (!ValidarCedula(idClean))
                        {
                            errores.Add(string.Format("{0}: La cédula '{1}' no es válida (falló la verificación módulo 10 para cédulas ecuatorianas).", refEmp, idClean));
                        }
                    }
                    else if (emp.empleado.tipIdRet == "R" && idClean.Length != 13)
                    {
                        errores.Add(string.Format("{0}: El RUC '{1}' debe contener exactamente 13 dígitos.", refEmp, idClean));
                    }
                }

                if (string.IsNullOrWhiteSpace(emp.empleado.apellidoTrab))
                {
                    errores.Add(string.Format("{0}: El apellido del trabajador es obligatorio.", refEmp));
                }

                if (string.IsNullOrWhiteSpace(emp.empleado.nombreTrab))
                {
                    errores.Add(string.Format("{0}: El nombre del trabajador es obligatorio.", refEmp));
                }

                if (string.IsNullOrWhiteSpace(emp.empleado.estab) || emp.empleado.estab.Length != 3)
                {
                    errores.Add(string.Format("{0}: El código de establecimiento debe tener 3 dígitos (ej: 001).", refEmp));
                }

                decimal sumaCalc = Math.Round(emp.suelSal + emp.sobSuelComRemu + emp.partUtil + emp.impRentEmpl, 2);
                if (Math.Abs(emp.ingGravConEsteEmpl - sumaCalc) > 0.05m)
                {
                    errores.Add(string.Format("{0}: El total de ingresos gravados con este empleador (${1:F2}) no coincide con la suma de componentes (${2:F2}).",
                        refEmp, emp.ingGravConEsteEmpl, sumaCalc));
                }

                decimal materiaGravada = Math.Round(emp.suelSal + emp.sobSuelComRemu, 2);
                decimal maxAporte = Math.Round(materiaGravada * 0.0945m + 0.05m, 2);
                if (emp.apoPerIess > maxAporte)
                {
                    errores.Add(string.Format("{0}: El aporte personal al IESS (${1:F2}) no puede ser superior al 9.45% de la materia gravada (sueldos + sobretiempos = ${2:F2}). Máximo permitido: ${3:F2}.",
                        refEmp, emp.apoPerIess, materiaGravada, Math.Round(materiaGravada * 0.0945m, 2)));
                }

                decimal impEsperado = CalcularImpuestoRenta(cab.anio, emp.basImp);
                if (Math.Abs(emp.impRentCaus - impEsperado) > 0.05m)
                {
                    errores.Add(string.Format("{0}: El impuesto causado (${1:F2}) no coincide con la tabla oficial {2} para la base imponible ${3:F2} (debe ser ${4:F2}).",
                        refEmp, emp.impRentCaus, cab.anio, emp.basImp, impEsperado));
                }

                if (emp.basImp < 0m)
                {
                    errores.Add(string.Format("{0}: La base imponible no puede ser negativa.", refEmp));
                }
            }

            return errores;
        }

        // ==========================================
        // GENERACIÓN XML OFICIAL COMPATIBLE CON DIMM
        // ==========================================

        private static string Fmt(decimal val)
        {
            return val.ToString("0.00", CultureInfo.InvariantCulture);
        }

        public static string LimpiarTextoDimm(string texto)
        {
            if (string.IsNullOrWhiteSpace(texto))
                return string.Empty;

            string s = texto.Trim().ToUpperInvariant();
            s = s.Replace("Á", "A")
                 .Replace("É", "E")
                 .Replace("Í", "I")
                 .Replace("Ó", "O")
                 .Replace("Ú", "U")
                 .Replace("Ü", "U")
                 .Replace("À", "A")
                 .Replace("È", "E")
                 .Replace("Ì", "I")
                 .Replace("Ò", "O")
                 .Replace("Ù", "U");

            var sb = new StringBuilder();
            foreach (char c in s)
            {
                if ((c >= 'A' && c <= 'Z') || c == ' ' || c == 'Ñ')
                {
                    sb.Append(c);
                }
            }

            return System.Text.RegularExpressions.Regex.Replace(sb.ToString().Trim(), @"\s+", " ");
        }

        public static byte[] GenerarZipRdep(RdepCabecera cab, List<RdepRegistro> empleados)
        {
            string xml = GenerarXmlRdep(cab, empleados);
            string ruc = string.IsNullOrWhiteSpace(cab.numRuc) ? "EMPLEADOR" : cab.numRuc.Trim();
            using (var salida = new MemoryStream())
            {
                using (var zip = new ZipArchive(salida, ZipArchiveMode.Create, true))
                {
                    var entry = zip.CreateEntry(string.Format("RDEP_{0}_{1}.xml", ruc, cab.anio), CompressionLevel.Optimal);
                    // El mismo XML produce el mismo ZIP; no crea versiones por la hora de descarga.
                    entry.LastWriteTime = new DateTimeOffset(2000, 1, 1, 0, 0, 0, TimeSpan.Zero);
                    using (var writer = new StreamWriter(entry.Open(), new UTF8Encoding(false))) writer.Write(xml);
                }
                return salida.ToArray();
            }
        }

        public static string GenerarXmlRdep(RdepCabecera cab, List<RdepRegistro> empleados)
        {
            var doc = new XDocument(
                new XDeclaration("1.0", "UTF-8", null)
            );

            var root = new XElement("rdep",
                new XElement("numRuc", (cab.numRuc ?? "").Trim()),
                new XElement("anio", cab.anio),
                new XElement("tipoEmpleador", cab.tipoEmpleador ?? "PRIVADO_MIXTO"),
                new XElement("enteSegSocial", cab.enteSegSocial ?? "IESS")
            );

            var retRelDep = new XElement("retRelDep");

            foreach (var r in empleados)
            {
                RecalcularTotalesEmpleado(r, cab);
                var emp = r.empleado ?? new RdepEmpleado();

                var item = new XElement("datRetRelDep",
                    new XElement("empleado",
                        new XElement("benGalpg", emp.benGalpg ?? "NO"),
                        new XElement("enfcatastro", emp.enfcatastro ?? "NO"),
                        new XElement("numCargRebGastPers", emp.numCargRebGastPers),
                        new XElement("tipIdRet", emp.tipIdRet ?? "C"),
                        new XElement("idRet", (emp.idRet ?? "").Trim()),
                        new XElement("apellidoTrab", LimpiarTextoDimm(emp.apellidoTrab)),
                        new XElement("nombreTrab", LimpiarTextoDimm(emp.nombreTrab)),
                        new XElement("estab", (emp.estab ?? "001").Trim()),
                        new XElement("residenciaTrab", emp.residenciaTrab ?? "01"),
                        new XElement("paisResidencia", emp.residenciaTrab == "02" ? ObtenerCodigoPais(emp.paisResidencia) : "593"),
                        new XElement("aplicaConvenio", (emp.residenciaTrab == "02" && !string.IsNullOrWhiteSpace(emp.aplicaConvenio)) ? emp.aplicaConvenio : "NA"),
                        new XElement("tipoTrabajDiscap", emp.tipoTrabajDiscap ?? "01"),
                        new XElement("porcentajeDiscap", emp.porcentajeDiscap),
                        new XElement("tipIdDiscap", emp.tipIdDiscap ?? "N"),
                        new XElement("idDiscap", string.IsNullOrWhiteSpace(emp.idDiscap) ? "999" : emp.idDiscap)
                    ),
                    new XElement("suelSal", Fmt(r.suelSal)),
                    new XElement("sobSuelComRemu", Fmt(r.sobSuelComRemu)),
                    new XElement("partUtil", Fmt(r.partUtil)),
                    new XElement("intGrabGen", Fmt(r.intGrabGen)),
                    new XElement("impRentEmpl", Fmt(r.impRentEmpl)),
                    new XElement("decimTer", Fmt(r.decimTer)),
                    new XElement("decimCuar", Fmt(r.decimCuar)),
                    new XElement("fondoReserva", Fmt(r.fondoReserva)),
                    new XElement("salarioDigno", Fmt(r.salarioDigno)),
                    new XElement("otrosIngRenGrav", Fmt(r.otrosIngRenGrav)),
                    new XElement("ingGravConEsteEmpl", Fmt(r.ingGravConEsteEmpl)),
                    new XElement("sisSalNet", r.sisSalNet > 0 ? r.sisSalNet : 1),
                    new XElement("apoPerIess", Fmt(r.apoPerIess)),
                    new XElement("aporPerIessConOtrosEmpls", Fmt(r.aporPerIessConOtrosEmpls)),
                    new XElement("deducVivienda", Fmt(r.deducVivienda)),
                    new XElement("deducSalud", Fmt(r.deducSalud)),
                    new XElement("deducEducartcult", Fmt(r.deducEducartcult)),
                    new XElement("deducAliement", Fmt(r.deducAliement)),
                    new XElement("deducVestim", Fmt(r.deducVestim)),
                    new XElement("deduccionTurismo", Fmt(r.deduccionTurismo)),
                    new XElement("exoDiscap", Fmt(r.exoDiscap)),
                    new XElement("exoTerEd", Fmt(r.exoTerEd)),
                    new XElement("basImp", Fmt(r.basImp)),
                    new XElement("impRentCaus", Fmt(r.impRentCaus)),
                    new XElement("rebajaGastosPersonales", Fmt(r.rebajaGastosPersonales)),
                    new XElement("impuestoRentaRebajaGastosPersonales", Fmt(r.impuestoRentaRebajaGastosPersonales)),
                    new XElement("valRetAsuOtrosEmpls", Fmt(r.valRetAsuOtrosEmpls)),
                    new XElement("valImpAsuEsteEmpl", Fmt(r.valImpAsuEsteEmpl)),
                    new XElement("valRet", Fmt(r.valRet))
                );

                retRelDep.Add(item);
            }

            root.Add(retRelDep);
            doc.Add(root);

            using (var memoryStream = new MemoryStream())
            {
                using (var writer = new StreamWriter(memoryStream, new UTF8Encoding(false)))
                {
                    doc.Save(writer, SaveOptions.None);
                }
                return Encoding.UTF8.GetString(memoryStream.ToArray());
            }
        }

        private static readonly Dictionary<string, string> PaisToCodigo = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "AFGANISTÁN", "004" }, { "AFGANISTAN", "004" },
            { "ALBANIA", "008" },
            { "ALEMANIA", "276" },
            { "ANDORRA", "020" },
            { "ANGOLA", "024" },
            { "ANTIGUA Y BARBUDA", "028" },
            { "ARABIA SAUDITA", "682" },
            { "ARGELIA", "012" },
            { "ARGENTINA", "032" },
            { "ARMENIA", "051" },
            { "ARUBA", "531" },
            { "AUSTRALIA", "036" },
            { "AUSTRIA", "040" },
            { "AZERBAYÁN", "031" }, { "AZERBAIYAN", "031" },
            { "BAHAMAS", "044" },
            { "BAHREIN", "048" },
            { "BANGLADESH", "050" },
            { "BARBADOS", "052" },
            { "BÉLGICA", "056" }, { "BELGICA", "056" },
            { "BELICE", "084" },
            { "BENIN", "204" },
            { "BERMUDAS", "060" },
            { "BIELORRUSIA", "112" },
            { "BOLIVIA", "068" },
            { "BOSNIA Y HERZEGOVINA", "070" },
            { "BOTSWANA", "072" },
            { "BRASIL", "076" },
            { "BRUNEI", "096" },
            { "BULGARIA", "100" },
            { "BURKINA FASO", "854" },
            { "BURUNDI", "108" },
            { "BUTÁN", "064" }, { "BUTAN", "064" },
            { "CABO VERDE", "132" },
            { "CAMBOYA", "116" },
            { "CAMERÚN", "120" }, { "CAMERUN", "120" },
            { "CANADÁ", "124" }, { "CANADA", "124" },
            { "CHAD", "148" },
            { "CHILE", "152" },
            { "CHINA", "156" },
            { "CHIPRE", "196" },
            { "COLOMBIA", "170" },
            { "COMORAS", "174" },
            { "CONGO", "178" },
            { "COREA DEL NORTE", "408" },
            { "COREA DEL SUR", "410" },
            { "COSTA DE MARFIL", "384" },
            { "COSTA RICA", "188" },
            { "CROACIA", "191" },
            { "CUBA", "192" },
            { "CURAZAO", "530" },
            { "DINAMARCA", "208" },
            { "DOMINICA", "212" },
            { "ECUADOR", "593" },
            { "EGIPTO", "818" },
            { "EL SALVADOR", "222" },
            { "EMIRATOS ÁRABES UNIDOS", "784" }, { "EMIRATOS ARABES UNIDOS", "784" },
            { "ERITREA", "232" },
            { "ESLOVAQUIA", "703" },
            { "ESLOVENIA", "705" },
            { "ESPAÑA", "724" }, { "ESPANA", "724" },
            { "ESTADOS UNIDOS", "840" }, { "EEUU", "840" }, { "USA", "840" },
            { "ESTONIA", "233" },
            { "ETIOPÍA", "231" }, { "ETIOPIA", "231" },
            { "FILIPINAS", "608" },
            { "FINLANDIA", "246" },
            { "FIYI", "242" },
            { "FRANCIA", "250" },
            { "GABÓN", "266" }, { "GABON", "266" },
            { "GAMBIA", "270" },
            { "GEORGIA", "268" },
            { "GHANA", "288" },
            { "GIBRALTAR", "292" },
            { "GRANADA", "308" },
            { "GRECIA", "300" },
            { "GROENLANDIA", "304" },
            { "GUATEMALA", "320" },
            { "GUINEA", "324" },
            { "GUINEA ECUATORIAL", "226" },
            { "GUINEA-BISSAU", "624" },
            { "GUYANA", "328" },
            { "HAITÍ", "332" }, { "HAITI", "332" },
            { "HONDURAS", "340" },
            { "HONG KONG", "344" },
            { "HUNGRÍA", "348" }, { "HUNGRIA", "348" },
            { "INDIA", "356" },
            { "INDONESIA", "360" },
            { "IRAK", "368" },
            { "IRÁN", "364" }, { "IRAN", "364" },
            { "IRLANDA", "372" },
            { "ISLANDIA", "352" },
            { "ISLAS CAIMÁN", "136" }, { "ISLAS CAIMAN", "136" },
            { "ISLAS VÍRGENES BRITÁNICAS", "092" }, { "ISLAS VIRGENES BRITANICAS", "092" },
            { "ISLAS VÍRGENES DE EE.UU.", "850" },
            { "ISRAEL", "376" },
            { "ITALIA", "380" },
            { "JAMAICA", "388" },
            { "JAPÓN", "392" }, { "JAPON", "392" },
            { "JORDANIA", "400" },
            { "KAZAJISTÁN", "398" }, { "KAZAJISTAN", "398" },
            { "KENIA", "404" },
            { "KIRGUISTÁN", "417" }, { "KIRGUISTAN", "417" },
            { "KUWAIT", "414" },
            { "LAOS", "418" },
            { "LESOTO", "426" },
            { "LETONIA", "428" },
            { "LÍBANO", "422" }, { "LIBANO", "422" },
            { "LIBERIA", "430" },
            { "LIBIA", "434" },
            { "LIECHTENSTEIN", "438" },
            { "LITUANIA", "440" },
            { "LUXEMBURGO", "442" },
            { "MACAO", "446" },
            { "MACEDONIA DEL NORTE", "807" },
            { "MADAGASCAR", "450" },
            { "MALASIA", "458" },
            { "MALAWI", "454" },
            { "MALDIVAS", "462" },
            { "MALÍ", "466" }, { "MALI", "466" },
            { "MALTA", "470" },
            { "MARRUECOS", "504" },
            { "MAURICIO", "480" },
            { "MAURITANIA", "478" },
            { "MÉXICO", "484" }, { "MEXICO", "484" },
            { "MÓNACO", "492" }, { "MONACO", "492" },
            { "MONGOLIA", "496" },
            { "MONTENEGRO", "499" },
            { "MOZAMBIQUE", "508" },
            { "MYANMAR", "104" },
            { "NAMIBIA", "516" },
            { "NEPAL", "524" },
            { "NICARAGUA", "558" },
            { "NÍGER", "562" }, { "NIGER", "562" },
            { "NIGERIA", "566" },
            { "NORUEGA", "578" },
            { "NUEVA ZELANDA", "554" },
            { "OMÁN", "512" }, { "OMAN", "512" },
            { "PAÍSES BAJOS", "528" }, { "PAISES BAJOS", "528" }, { "HOLANDA", "528" },
            { "PAKISTÁN", "586" }, { "PAKISTAN", "586" },
            { "PALESTINA", "275" },
            { "PANAMÁ", "591" }, { "PANAMA", "591" },
            { "PAPÚA NUEVA GUINEA", "598" }, { "PAPUA NUEVA GUINEA", "598" },
            { "PARAGUAY", "600" },
            { "PERÚ", "604" }, { "PERU", "604" },
            { "POLONIA", "616" },
            { "PORTUGAL", "620" },
            { "PUERTO RICO", "630" },
            { "QATAR", "634" },
            { "REINO UNIDO", "826" }, { "INGLATERRA", "826" },
            { "REPÚBLICA CHECA", "203" }, { "REPUBLICA CHECA", "203" },
            { "REPÚBLICA DOMINICANA", "214" }, { "REPUBLICA DOMINICANA", "214" },
            { "RUMANÍA", "642" }, { "RUMANIA", "642" },
            { "RUSIA", "643" },
            { "RUANDA", "646" },
            { "SAN MARINO", "674" },
            { "SENEGAL", "686" },
            { "SERBIA", "688" },
            { "SINGAPUR", "702" },
            { "SIRIA", "760" },
            { "SOMALIA", "706" },
            { "SRI LANKA", "144" },
            { "SUDÁFRICA", "710" }, { "SUDAFRICA", "710" },
            { "SUDÁN", "729" }, { "SUDAN", "729" },
            { "SUECIA", "752" },
            { "SUIZA", "756" },
            { "SURINAM", "740" },
            { "TAILANDIA", "764" },
            { "TAIWÁN", "158" }, { "TAIWAN", "158" },
            { "TANZANIA", "834" },
            { "TAYIKISTÁN", "762" }, { "TAYIKISTAN", "762" },
            { "TOGO", "768" },
            { "TRINIDAD Y TOBAGO", "780" },
            { "TÚNEZ", "788" }, { "TUNEZ", "788" },
            { "TURQUÍA", "792" }, { "TURQUIA", "792" },
            { "UCRANIA", "804" },
            { "UGANDA", "800" },
            { "URUGUAY", "858" },
            { "UZBEKISTÁN", "860" }, { "UZBEKISTAN", "860" },
            { "VATICANO", "336" },
            { "VENEZUELA", "862" },
            { "VIETNAM", "704" },
            { "YEMEN", "887" },
            { "ZAMBIA", "894" },
            { "ZIMBABWE", "716" }
        };

        private static readonly Dictionary<string, string> CodigoAPais = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "593", "ECUADOR" },
            { "004", "AFGANISTÁN" },
            { "008", "ALBANIA" },
            { "276", "ALEMANIA" },
            { "020", "ANDORRA" },
            { "024", "ANGOLA" },
            { "028", "ANTIGUA Y BARBUDA" },
            { "682", "ARABIA SAUDITA" },
            { "012", "ARGELIA" },
            { "032", "ARGENTINA" },
            { "051", "ARMENIA" },
            { "531", "ARUBA" },
            { "036", "AUSTRALIA" },
            { "040", "AUSTRIA" },
            { "031", "AZERBAYÁN" },
            { "044", "BAHAMAS" },
            { "048", "BAHREIN" },
            { "050", "BANGLADESH" },
            { "052", "BARBADOS" },
            { "056", "BÉLGICA" },
            { "084", "BELICE" },
            { "204", "BENIN" },
            { "060", "BERMUDAS" },
            { "112", "BIELORRUSIA" },
            { "068", "BOLIVIA" },
            { "070", "BOSNIA Y HERZEGOVINA" },
            { "072", "BOTSWANA" },
            { "076", "BRASIL" },
            { "096", "BRUNEI" },
            { "100", "BULGARIA" },
            { "854", "BURKINA FASO" },
            { "108", "BURUNDI" },
            { "064", "BUTÁN" },
            { "132", "CABO VERDE" },
            { "116", "CAMBOYA" },
            { "120", "CAMERÚN" },
            { "124", "CANADÁ" },
            { "148", "CHAD" },
            { "152", "CHILE" },
            { "156", "CHINA" },
            { "196", "CHIPRE" },
            { "170", "COLOMBIA" },
            { "105", "COLOMBIA" },
            { "174", "COMORAS" },
            { "178", "CONGO" },
            { "408", "COREA DEL NORTE" },
            { "410", "COREA DEL SUR" },
            { "384", "COSTA DE MARFIL" },
            { "188", "COSTA RICA" },
            { "191", "CROACIA" },
            { "192", "CUBA" },
            { "530", "CURAZAO" },
            { "208", "DINAMARCA" },
            { "212", "DOMINICA" },
            { "818", "EGIPTO" },
            { "222", "EL SALVADOR" },
            { "784", "EMIRATOS ÁRABES UNIDOS" },
            { "232", "ERITREA" },
            { "703", "ESLOVAQUIA" },
            { "705", "ESLOVENIA" },
            { "724", "ESPAÑA" },
            { "840", "ESTADOS UNIDOS" },
            { "382", "ESTADOS UNIDOS" },
            { "233", "ESTONIA" },
            { "231", "ETIOPÍA" },
            { "608", "FILIPINAS" },
            { "246", "FINLANDIA" },
            { "242", "FIYI" },
            { "250", "FRANCIA" },
            { "266", "GABÓN" },
            { "270", "GAMBIA" },
            { "268", "GEORGIA" },
            { "288", "GHANA" },
            { "292", "GIBRALTAR" },
            { "308", "GRANADA" },
            { "300", "GRECIA" },
            { "304", "GROENLANDIA" },
            { "320", "GUATEMALA" },
            { "324", "GUINEA" },
            { "226", "GUINEA ECUATORIAL" },
            { "624", "GUINEA-BISSAU" },
            { "328", "GUYANA" },
            { "332", "HAITÍ" },
            { "340", "HONDURAS" },
            { "344", "HONG KONG" },
            { "348", "HUNGRÍA" },
            { "356", "INDIA" },
            { "360", "INDONESIA" },
            { "368", "IRAK" },
            { "364", "IRÁN" },
            { "372", "IRLANDA" },
            { "352", "ISLANDIA" },
            { "136", "ISLAS CAIMÁN" },
            { "092", "ISLAS VÍRGENES BRITÁNICAS" },
            { "850", "ISLAS VÍRGENES DE EE.UU." },
            { "376", "ISRAEL" },
            { "380", "ITALIA" },
            { "388", "JAMAICA" },
            { "392", "JAPÓN" },
            { "400", "JORDANIA" },
            { "398", "KAZAJISTÁN" },
            { "404", "KENIA" },
            { "417", "KIRGUISTÁN" },
            { "414", "KUWAIT" },
            { "418", "LAOS" },
            { "426", "LESOTO" },
            { "428", "LETONIA" },
            { "422", "LÍBANO" },
            { "430", "LIBERIA" },
            { "434", "LIBIA" },
            { "438", "LIECHTENSTEIN" },
            { "440", "LITUANIA" },
            { "442", "LUXEMBURGO" },
            { "446", "MACAO" },
            { "807", "MACEDONIA DEL NORTE" },
            { "450", "MADAGASCAR" },
            { "458", "MALASIA" },
            { "454", "MALAWI" },
            { "462", "MALDIVAS" },
            { "466", "MALÍ" },
            { "470", "MALTA" },
            { "504", "MARRUECOS" },
            { "480", "MAURICIO" },
            { "478", "MAURITANIA" },
            { "484", "MÉXICO" },
            { "492", "MÓNACO" },
            { "496", "MONGOLIA" },
            { "499", "MONTENEGRO" },
            { "508", "MOZAMBIQUE" },
            { "104", "MYANMAR" },
            { "516", "NAMIBIA" },
            { "524", "NEPAL" },
            { "558", "NICARAGUA" },
            { "562", "NÍGER" },
            { "566", "NIGERIA" },
            { "578", "NORUEGA" },
            { "554", "NUEVA ZELANDA" },
            { "512", "OMÁN" },
            { "528", "PAÍSES BAJOS" },
            { "586", "PAKISTÁN" },
            { "275", "PALESTINA" },
            { "591", "PANAMÁ" },
            { "598", "PAPÚA NUEVA GUINEA" },
            { "600", "PARAGUAY" },
            { "604", "PERÚ" },
            { "110", "PERÚ" },
            { "616", "POLONIA" },
            { "620", "PORTUGAL" },
            { "630", "PUERTO RICO" },
            { "634", "QATAR" },
            { "826", "REINO UNIDO" },
            { "203", "REPÚBLICA CHECA" },
            { "214", "REPÚBLICA DOMINICANA" },
            { "642", "RUMANÍA" },
            { "643", "RUSIA" },
            { "646", "RUANDA" },
            { "674", "SAN MARINO" },
            { "686", "SENEGAL" },
            { "688", "SERBIA" },
            { "702", "SINGAPUR" },
            { "760", "SIRIA" },
            { "706", "SOMALIA" },
            { "144", "SRI LANKA" },
            { "710", "SUDÁFRICA" },
            { "729", "SUDÁN" },
            { "752", "SUECIA" },
            { "756", "SUIZA" },
            { "740", "SURINAM" },
            { "764", "TAILANDIA" },
            { "158", "TAIWÁN" },
            { "834", "TANZANIA" },
            { "762", "TAYIKISTÁN" },
            { "768", "TOGO" },
            { "780", "TRINIDAD Y TOBAGO" },
            { "788", "TÚNEZ" },
            { "792", "TURQUÍA" },
            { "804", "UCRANIA" },
            { "800", "UGANDA" },
            { "858", "URUGUAY" },
            { "860", "UZBEKISTÁN" },
            { "336", "VATICANO" },
            { "862", "VENEZUELA" },
            { "133", "VENEZUELA" },
            { "704", "VIETNAM" },
            { "887", "YEMEN" },
            { "894", "ZAMBIA" },
            { "716", "ZIMBABWE" }
        };

        public static string ObtenerCodigoPais(string nombreOPais)
        {
            if (string.IsNullOrWhiteSpace(nombreOPais)) return "593";
            string s = nombreOPais.Trim();
            if (s.Length == 3 && int.TryParse(s, out _)) return s;
            if (PaisToCodigo.TryGetValue(s, out string cod)) return cod;
            return "593";
        }

        public static string ObtenerNombrePais(string codOPais)
        {
            if (string.IsNullOrWhiteSpace(codOPais)) return "";
            string s = codOPais.Trim();
            if (CodigoAPais.TryGetValue(s, out string nombre)) return nombre;
            return s;
        }
    }
}
