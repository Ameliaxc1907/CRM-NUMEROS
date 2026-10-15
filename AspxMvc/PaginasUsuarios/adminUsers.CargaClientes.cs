using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text.RegularExpressions;
using System.Web;
using System.Web.UI;
using System.Xml.Linq;
using DocumentFormat.OpenXml.Packaging;
using OpenXmlCell = DocumentFormat.OpenXml.Spreadsheet.Cell;
using OpenXmlCellValues = DocumentFormat.OpenXml.Spreadsheet.CellValues;
using OpenXmlRow = DocumentFormat.OpenXml.Spreadsheet.Row;
using OpenXmlSheet = DocumentFormat.OpenXml.Spreadsheet.Sheet;
using OpenXmlSharedStringItem = DocumentFormat.OpenXml.Spreadsheet.SharedStringItem;

namespace AspxMvc.PaginasUsuarios
{
    public partial class adminUsers
    {
        class ResultadoCargaClientes
        {
            public int Leidos { get; set; }
            public int Insertados { get; set; }
            public int Duplicados { get; set; }
            public int Errores { get; set; }
            public int TablasLimpiadas { get; set; }
            public List<string> Detalles { get; set; }

            public ResultadoCargaClientes()
            {
                Detalles = new List<string>();
            }
        }

        class ClienteExcelPendiente
        {
            public Datos.CLIENTES Cliente { get; set; }
            public string ClaveSri { get; set; }
            public string ClaveIess { get; set; }
            public string ClaveMunicipio { get; set; }
            public string ClaveMinisterio { get; set; }
            public string ClaveOtros { get; set; }
            public string Correo { get; set; }
            public string Telefono { get; set; }
            public bool Sociedad { get; set; }
        }

        class ExcelClientesWorkbook : IDisposable
        {
            SpreadsheetDocument documento;
            WorkbookPart workbookPart;
            Dictionary<int, string> sharedStrings;
            Dictionary<int, Dictionary<int, string>> filas;

            public int MaxRow { get; private set; }

            public ExcelClientesWorkbook(string rutaArchivo)
            {
                documento = SpreadsheetDocument.Open(rutaArchivo, false);
                workbookPart = documento.WorkbookPart;
                sharedStrings = new Dictionary<int, string>();
                if (workbookPart.SharedStringTablePart != null)
                {
                    int indice = 0;
                    foreach (OpenXmlSharedStringItem item in workbookPart.SharedStringTablePart.SharedStringTable.Elements<OpenXmlSharedStringItem>())
                        sharedStrings[indice++] = item.InnerText;
                }
            }

            public void SelectWorksheet(string nombreHoja)
            {
                OpenXmlSheet hoja = workbookPart.Workbook.Sheets.Elements<OpenXmlSheet>()
                    .FirstOrDefault(a => string.Equals(a.Name, nombreHoja, StringComparison.OrdinalIgnoreCase));
                if (hoja == null)
                    throw new Exception("No se encontró la hoja " + nombreHoja + " en el archivo Excel.");

                WorksheetPart parte = (WorksheetPart)workbookPart.GetPartById(hoja.Id);
                filas = new Dictionary<int, Dictionary<int, string>>();
                MaxRow = 0;
                foreach (OpenXmlRow row in parte.Worksheet.Descendants<OpenXmlRow>())
                {
                    int numeroFila = Convert.ToInt32(row.RowIndex.Value);
                    MaxRow = Math.Max(MaxRow, numeroFila);
                    Dictionary<int, string> celdas = new Dictionary<int, string>();
                    foreach (OpenXmlCell cell in row.Elements<OpenXmlCell>())
                    {
                        int columna = ColumnaDesdeReferencia(cell.CellReference);
                        celdas[columna] = ValorCelda(cell);
                    }
                    filas[numeroFila] = celdas;
                }
            }

            public string GetCellValue(int fila, int columna)
            {
                Dictionary<int, string> celdas;
                string valor;
                if (filas != null && filas.TryGetValue(fila, out celdas) && celdas.TryGetValue(columna, out valor))
                    return (valor ?? "").Trim();
                return "";
            }

            string ValorCelda(OpenXmlCell cell)
            {
                string valor = cell.InnerText ?? "";
                if (cell.DataType != null && cell.DataType.Value == OpenXmlCellValues.SharedString)
                {
                    int indice;
                    if (int.TryParse(valor, out indice) && sharedStrings.ContainsKey(indice))
                        return sharedStrings[indice];
                    return "";
                }
                if (cell.DataType != null && cell.DataType.Value == OpenXmlCellValues.InlineString)
                    return cell.InnerText;
                return valor;
            }

            int ColumnaDesdeReferencia(string referencia)
            {
                int columna = 0;
                foreach (char c in referencia)
                {
                    if (!char.IsLetter(c))
                        break;
                    columna = (columna * 26) + (char.ToUpperInvariant(c) - 'A' + 1);
                }
                return columna;
            }

            public void Dispose()
            {
                if (documento != null)
                    documento.Dispose();
            }
        }

        bool UsuarioAdminCargaClientes()
        {
            return Clases.AccesoAdministrador.Actual
                || string.Equals((Session["userName"] ?? "").ToString().Trim(), "ADMIN", StringComparison.OrdinalIgnoreCase);
        }

        string CortarCargaClientes(string valor, int maximo)
        {
            valor = (valor ?? "").Trim();
            if (maximo > 0 && valor.Length > maximo)
                return valor.Substring(0, maximo);
            return valor;
        }

        void AgregarDetalleCarga(ResultadoCargaClientes resultado, string detalle)
        {
            if (resultado.Detalles.Count < 300)
                resultado.Detalles.Add(detalle);
        }

        string TextoExcel(ExcelClientesWorkbook documento, int fila, int columna)
        {
            return documento.GetCellValue(fila, columna);
        }

        string NormalizarIdentificacion(string identificacion)
        {
            return Regex.Replace(identificacion ?? "", @"[^0-9]", "");
        }

        string TipoIdentificacionPorNumero(string identificacion)
        {
            if (identificacion.Length == 10)
                return "05";
            if (identificacion.Length == 13)
                return "04";
            return "06";
        }

        bool EsSociedadExcel(string nombre, string identificacion)
        {
            string mayuscula = (nombre ?? "").ToUpperInvariant();
            return identificacion.Length == 13 ||
                   mayuscula.Contains(" S.A") ||
                   mayuscula.Contains(" CIA") ||
                   mayuscula.Contains(" CÍA") ||
                   mayuscula.Contains(" LTDA") ||
                   mayuscula.Contains(" SAS");
        }

        string EstadoExcel(string estado)
        {
            estado = (estado ?? "").Trim().ToUpperInvariant();
            if (estado == "INACTIVO" || estado == "I")
                return "I";
            return "A";
        }

        DateTime? FechaExcel(ExcelClientesWorkbook documento, int fila, int columna)
        {
            string texto = TextoExcel(documento, fila, columna);
            if (texto == "")
                return null;

            DateTime fecha;
            if (DateTime.TryParse(texto, CultureInfo.CurrentCulture, DateTimeStyles.None, out fecha))
                return fecha;
            if (DateTime.TryParse(texto, new CultureInfo("es-EC"), DateTimeStyles.None, out fecha))
                return fecha;

            double oa;
            if (double.TryParse(texto, NumberStyles.Any, CultureInfo.InvariantCulture, out oa) && oa > 0)
                return DateTime.FromOADate(oa);
            return null;
        }

        decimal? DecimalExcel(ExcelClientesWorkbook documento, int fila, int columna)
        {
            string texto = TextoExcel(documento, fila, columna).Replace("$", "").Trim();
            decimal valor;
            if (decimal.TryParse(texto, NumberStyles.Any, CultureInfo.CurrentCulture, out valor))
                return valor;
            if (decimal.TryParse(texto, NumberStyles.Any, CultureInfo.InvariantCulture, out valor))
                return valor;
            return null;
        }

        int? IdPeriodicidadPorTexto(Dictionary<string, int> periodicidades, string texto)
        {
            texto = (texto ?? "").Trim().ToUpperInvariant();
            if (texto == "")
                return null;
            foreach (KeyValuePair<string, int> item in periodicidades)
            {
                if (texto == item.Key || texto.Contains(item.Key) || item.Key.Contains(texto))
                    return item.Value;
            }
            return null;
        }

        int? IdCanalPorTexto(Dictionary<string, int> canales, string texto)
        {
            texto = (texto ?? "").Trim().ToUpperInvariant();
            if (texto == "")
                return null;
            foreach (KeyValuePair<string, int> item in canales)
            {
                if (texto == item.Key || texto.Contains(item.Key) || item.Key.Contains(texto))
                    return item.Value;
            }
            return null;
        }

        void AsignarNombresNaturales(Datos.CLIENTES cliente, string nombreCompleto)
        {
            string[] partes = Regex.Split((nombreCompleto ?? "").Trim(), @"\s+").Where(a => a != "").ToArray();
            cliente.apellidoPaterno = partes.Length > 0 ? partes[0] : "";
            cliente.apellidoMaterno = partes.Length > 1 ? partes[1] : "";
            cliente.nombre1 = partes.Length > 2 ? partes[2] : "";
            cliente.nombre2 = partes.Length > 3 ? string.Join(" ", partes.Skip(3).ToArray()) : "";
        }

        bool TieneValorServicio(string valor)
        {
            valor = (valor ?? "").Trim();
            return valor != "" && valor != "0";
        }

        bool ValidarEncabezadosCarga(ExcelClientesWorkbook documento, out string mensaje)
        {
            string nombre = TextoExcel(documento, 3, 2).ToUpperInvariant();
            string ruc = TextoExcel(documento, 3, 3).ToUpperInvariant();
            if (nombre != "NOMBRE CLIENTE" || ruc != "RUC")
            {
                mensaje = "La hoja Inicio no tiene la estructura esperada. Revise que la fila 3 contenga NOMBRE CLIENTE y RUC.";
                return false;
            }
            mensaje = "";
            return true;
        }

        void SanitizarExcelParaLectura(string origen, string destino)
        {
            XNamespace relNs = "http://schemas.openxmlformats.org/package/2006/relationships";
            using (ZipArchive entrada = ZipFile.OpenRead(origen))
            using (ZipArchive salida = ZipFile.Open(destino, ZipArchiveMode.Create))
            {
                foreach (ZipArchiveEntry entry in entrada.Entries)
                {
                    ZipArchiveEntry nuevo = salida.CreateEntry(entry.FullName, CompressionLevel.Optimal);
                    using (Stream origenStream = entry.Open())
                    using (Stream destinoStream = nuevo.Open())
                    {
                        if (entry.FullName.EndsWith(".rels", StringComparison.OrdinalIgnoreCase))
                        {
                            try
                            {
                                XDocument rels = XDocument.Load(origenStream, LoadOptions.PreserveWhitespace);
                                List<XElement> invalidos = rels.Root.Elements(relNs + "Relationship")
                                    .Where(a =>
                                    {
                                        string tipo = ((string)a.Attribute("Type") ?? "").ToLowerInvariant();
                                        string target = (string)a.Attribute("Target") ?? "";
                                        string targetMode = ((string)a.Attribute("TargetMode") ?? "").ToLowerInvariant();
                                        if (tipo.Contains("/hyperlink"))
                                            return true;
                                        return targetMode == "external" && !Uri.IsWellFormedUriString(target, UriKind.Absolute);
                                    })
                                    .ToList();
                                foreach (XElement invalido in invalidos)
                                    invalido.Remove();
                                rels.Save(destinoStream, SaveOptions.DisableFormatting);
                            }
                            catch
                            {
                                origenStream.Position = 0;
                                origenStream.CopyTo(destinoStream);
                            }
                        }
                        else
                        {
                            origenStream.CopyTo(destinoStream);
                        }
                    }
                }
            }
        }

        object DbValue(object valor)
        {
            return valor == null ? DBNull.Value : valor;
        }

        DataTable CrearTablaClientesBulk()
        {
            DataTable tabla = new DataTable();
            tabla.Columns.Add("nombreRazonSocial", typeof(string));
            tabla.Columns.Add("tipoIdentificacion", typeof(string));
            tabla.Columns.Add("numeroIdentificacion", typeof(string));
            tabla.Columns.Add("direccion", typeof(string));
            tabla.Columns.Add("telefonoConvencional", typeof(string));
            tabla.Columns.Add("celular", typeof(string));
            tabla.Columns.Add("correo", typeof(string));
            tabla.Columns.Add("tipo_cliente", typeof(string));
            tabla.Columns.Add("estado", typeof(string));
            tabla.Columns.Add("fechaIngreso", typeof(DateTime));
            tabla.Columns.Add("referencia", typeof(string));
            tabla.Columns.Add("representante", typeof(string));
            tabla.Columns.Add("fechaDeclaracionSRI", typeof(string));
            tabla.Columns.Add("fechaDeclaracionMun", typeof(string));
            tabla.Columns.Add("canal", typeof(string));
            tabla.Columns.Add("discapacidad", typeof(string));
            tabla.Columns.Add("terceraEdad", typeof(string));
            tabla.Columns.Add("apellidoPaterno", typeof(string));
            tabla.Columns.Add("apellidoMaterno", typeof(string));
            tabla.Columns.Add("nombre1", typeof(string));
            tabla.Columns.Add("nombre2", typeof(string));
            tabla.Columns.Add("personaNatural", typeof(string));
            tabla.Columns.Add("actividadContribuyente", typeof(string));
            tabla.Columns.Add("grupo", typeof(string));
            tabla.Columns.Add("periodicidad", typeof(int));
            tabla.Columns.Add("tarifaDevIva1", typeof(decimal));
            tabla.Columns.Add("tarifaConta", typeof(decimal));
            tabla.Columns.Add("tarifaDevIva2", typeof(decimal));
            tabla.Columns.Add("tarifaReporte", typeof(decimal));
            tabla.Columns.Add("tarifaNomina", typeof(decimal));
            return tabla;
        }

        DataTable CrearTablaClavesBulk()
        {
            DataTable tabla = new DataTable();
            tabla.Columns.Add("idCliente", typeof(int));
            tabla.Columns.Add("Institucion", typeof(string));
            tabla.Columns.Add("NombreUsuario", typeof(string));
            tabla.Columns.Add("Password", typeof(string));
            return tabla;
        }

        DataTable CrearTablaCorreosBulk()
        {
            DataTable tabla = new DataTable();
            tabla.Columns.Add("descripcion", typeof(string));
            tabla.Columns.Add("area", typeof(string));
            tabla.Columns.Add("estado", typeof(bool));
            tabla.Columns.Add("idCliente", typeof(int));
            tabla.Columns.Add("idContacto", typeof(int));
            return tabla;
        }

        DataTable CrearTablaTelefonosBulk()
        {
            DataTable tabla = new DataTable();
            tabla.Columns.Add("descripcion", typeof(string));
            tabla.Columns.Add("tipo", typeof(string));
            tabla.Columns.Add("area", typeof(string));
            tabla.Columns.Add("estado", typeof(bool));
            tabla.Columns.Add("idCliente", typeof(int));
            tabla.Columns.Add("idContacto", typeof(int));
            return tabla;
        }

        int VaciarDatosClientesExistentes(SqlConnection conexion, SqlTransaction transaccion)
        {
            string[] comandos = {
                "DELETE FROM GTSERVICIODEVREQ WHERE idClientesServicios IS NOT NULL",
                "DELETE FROM GTPAGOS WHERE idCliente IS NOT NULL OR idClienteServicio IS NOT NULL",
                "DELETE FROM GTPAGOSERVICIOS WHERE idCliente IS NOT NULL",
                "DELETE FROM GTCLIENTESSERVICIOS WHERE idCliente IS NOT NULL",
                "DELETE FROM GTCLIENTEPERIODSERV WHERE idCliente IS NOT NULL",
                "DELETE FROM CLIENTEPASSWORD WHERE idCliente IS NOT NULL",
                "DELETE FROM GTEMAILPARAM WHERE idCliente IS NOT NULL OR idContacto IS NOT NULL",
                "DELETE FROM GTTELEFONOSPARAM WHERE idCliente IS NOT NULL OR idContacto IS NOT NULL",
                "DELETE FROM GTCONTACTOS WHERE idCliente IS NOT NULL",
                "DELETE FROM GTACTIVIDADRELACION WHERE origen = 'CLIENTES' OR idCliente IS NOT NULL",
                "DELETE FROM GTCOMPRASDETALLE WHERE idFactura IN (SELECT sec FROM GTCOMPRAS WHERE idCliente IS NOT NULL)",
                "DELETE FROM GTCOMPRAS WHERE idCliente IS NOT NULL",
                "DELETE FROM GTDECLARACIONIVA WHERE idCliente IS NOT NULL",
                "DELETE FROM GTGASTOSBIENES WHERE idCliente IS NOT NULL",
                "DELETE FROM GTGASTOSDEPRECIACION WHERE idCliente IS NOT NULL",
                "DELETE FROM GTGASTOSEMP WHERE idCliente IS NOT NULL",
                "DELETE FROM GTGASTOSPERSONALES WHERE idCliente IS NOT NULL",
                "DELETE FROM GTGASTOSREBAJAS WHERE idCliente IS NOT NULL",
                "DELETE FROM GTGASTOSRENTAS WHERE idCliente IS NOT NULL",
                "DELETE FROM GTINGRESODETALLE WHERE idFactura IN (SELECT sec FROM GTINGRESOS WHERE idCliente IS NOT NULL)",
                "DELETE FROM GTINGRESORETE WHERE idFactura IN (SELECT sec FROM GTINGRESOS WHERE idCliente IS NOT NULL)",
                "DELETE FROM GTINGRESOS WHERE idCliente IS NOT NULL",
                "DELETE FROM GTINGRESOINFORMATIVO WHERE idCliente IS NOT NULL",
                "DELETE FROM GTINGRESOSOTROS WHERE idCliente IS NOT NULL",
                "DELETE FROM GTINGRESOSRELDEP WHERE idCliente IS NOT NULL",
                "DELETE FROM GTNOTASCREDITODETALLES WHERE idNC IN (SELECT sec FROM GTNOTASCREDITO WHERE idCliente IS NOT NULL)",
                "DELETE FROM GTNOTASCREDITO WHERE idCliente IS NOT NULL",
                "DELETE FROM GTNOTASCREDITOCOMPRASDETALLES WHERE idNC IN (SELECT sec FROM GTNOTASCREDITOCOMPRAS WHERE idCliente IS NOT NULL)",
                "DELETE FROM GTNOTASCREDITOCOMPRAS WHERE idCliente IS NOT NULL",
                "DELETE FROM GTRENTASEXENTAS WHERE idCliente IS NOT NULL",
                "UPDATE GTORDENES SET idCliente = NULL WHERE idCliente IS NOT NULL",
                "DELETE FROM CLIENTES"
            };

            int total = 0;
            foreach (string comandoTexto in comandos)
            {
                using (SqlCommand comando = new SqlCommand(comandoTexto, conexion, transaccion))
                {
                    comando.CommandTimeout = 600;
                    total += comando.ExecuteNonQuery();
                }
            }
            return total;
        }

        void EjecutarBulk(SqlConnection conexion, SqlTransaction transaccion, string tablaDestino, DataTable datos)
        {
            if (datos.Rows.Count == 0)
                return;
            using (SqlBulkCopy bulk = new SqlBulkCopy(conexion, SqlBulkCopyOptions.CheckConstraints | SqlBulkCopyOptions.TableLock, transaccion))
            {
                bulk.DestinationTableName = tablaDestino;
                bulk.BatchSize = 1000;
                bulk.BulkCopyTimeout = 600;
                foreach (DataColumn columna in datos.Columns)
                    bulk.ColumnMappings.Add(columna.ColumnName, columna.ColumnName);
                bulk.WriteToServer(datos);
            }
        }

        Dictionary<string, int> ObtenerIdsClientes(SqlConnection conexion, SqlTransaction transaccion)
        {
            Dictionary<string, int> ids = new Dictionary<string, int>();
            using (SqlCommand comando = new SqlCommand("SELECT codCliente, numeroIdentificacion FROM CLIENTES WHERE numeroIdentificacion IS NOT NULL", conexion, transaccion))
            {
                comando.CommandTimeout = 120;
                using (SqlDataReader reader = comando.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        string identificacion = reader["numeroIdentificacion"].ToString();
                        if (!ids.ContainsKey(identificacion))
                            ids.Add(identificacion, Convert.ToInt32(reader["codCliente"]));
                    }
                }
            }
            return ids;
        }

        void AgregarClaveCliente(DataTable claves, int idCliente, string institucion, string clave)
        {
            clave = CortarCargaClientes(clave, 50);
            if (clave == "")
                return;
            claves.Rows.Add(idCliente, CortarCargaClientes(institucion, 150), CortarCargaClientes(institucion, 50), clave);
        }

        ResultadoCargaClientes ImportarClientesDesdeExcel(string rutaArchivo)
        {
            ResultadoCargaClientes resultado = new ResultadoCargaClientes();
            HashSet<string> identificacionesImportadas = new HashSet<string>();
            List<ClienteExcelPendiente> pendientes = new List<ClienteExcelPendiente>();

            using (ExcelClientesWorkbook documento = new ExcelClientesWorkbook(rutaArchivo))
            {
                documento.SelectWorksheet("Inicio");

                string mensaje;
                if (!ValidarEncabezadosCarga(documento, out mensaje))
                    throw new Exception(mensaje);

                Dictionary<string, int> periodicidades = db.GTIVAPERIODICIDAD.Where(a => a.estado == true)
                    .ToList().GroupBy(a => (a.descripcion ?? "").Trim().ToUpperInvariant())
                    .ToDictionary(a => a.Key, a => a.First().idPeriodicidad);
                Dictionary<string, int> canales = db.GTCANAL.Where(a => a.estado == true)
                    .ToList().GroupBy(a => (a.descripcion ?? "").Trim().ToUpperInvariant())
                    .ToDictionary(a => a.Key, a => a.First().idCanal);

                int maxRows = documento.MaxRow;
                int filasVacias = 0;
                for (int fila = 4; fila <= maxRows; fila++)
                {
                    string nombre = CortarCargaClientes(TextoExcel(documento, fila, 2), 150);
                    string identificacion = CortarCargaClientes(NormalizarIdentificacion(TextoExcel(documento, fila, 3)), 15);
                    if (nombre == "" && identificacion == "")
                    {
                        filasVacias++;
                        if (filasVacias > 100)
                            break;
                        continue;
                    }
                    filasVacias = 0;
                    resultado.Leidos++;

                    if (nombre == "")
                    {
                        resultado.Errores++;
                        AgregarDetalleCarga(resultado, "Fila " + fila + ": nombre de cliente vacio.");
                        continue;
                    }
                    if (identificacion == "")
                    {
                        resultado.Errores++;
                        AgregarDetalleCarga(resultado, "Fila " + fila + ": RUC/cedula vacio para " + nombre + ".");
                        continue;
                    }
                    if (identificacionesImportadas.Contains(identificacion))
                    {
                        resultado.Duplicados++;
                        AgregarDetalleCarga(resultado, "Fila " + fila + ": identificacion duplicada en el archivo: " + identificacion + ".");
                        continue;
                    }

                    try
                    {
                        identificacionesImportadas.Add(identificacion);
                        string telefono = CortarCargaClientes(TextoExcel(documento, fila, 15), 50);
                        string correo = CortarCargaClientes(TextoExcel(documento, fila, 16).Replace("\n", "/"), 150);
                        string periodicidadTexto = TextoExcel(documento, fila, 18);
                        int? idPeriodicidad = IdPeriodicidadPorTexto(periodicidades, periodicidadTexto);
                        int? idCanal = IdCanalPorTexto(canales, TextoExcel(documento, fila, 34));
                        bool sociedad = EsSociedadExcel(nombre, identificacion);

                        Datos.CLIENTES cliente = new Datos.CLIENTES();
                        cliente.nombreRazonSocial = nombre;
                        cliente.numeroIdentificacion = identificacion;
                        cliente.tipoIdentificacion = CortarCargaClientes(TipoIdentificacionPorNumero(identificacion), 2);
                        cliente.tipo_cliente = sociedad ? "2" : "1";
                        cliente.personaNatural = sociedad ? "N" : "S";
                        cliente.estado = EstadoExcel(TextoExcel(documento, fila, 33));
                        cliente.fechaIngreso = FechaExcel(documento, fila, 35);
                        cliente.fechaDeclaracionSRI = CortarCargaClientes(TextoExcel(documento, fila, 9), 5);
                        cliente.fechaDeclaracionMun = CortarCargaClientes(TextoExcel(documento, fila, 10), 5);
                        cliente.grupo = CortarCargaClientes(TextoExcel(documento, fila, 11), 150);
                        cliente.representante = CortarCargaClientes(TextoExcel(documento, fila, 12), 150);
                        cliente.referencia = CortarCargaClientes(TextoExcel(documento, fila, 13), 150);
                        cliente.direccion = CortarCargaClientes(TextoExcel(documento, fila, 14), 500);
                        cliente.telefonoConvencional = telefono;
                        cliente.celular = telefono;
                        cliente.correo = correo;
                        cliente.actividadContribuyente = TextoExcel(documento, fila, 17);
                        cliente.periodicidad = idPeriodicidad;
                        cliente.canal = idCanal == null ? null : idCanal.Value.ToString();
                        cliente.discapacidad = TieneValorServicio(TextoExcel(documento, fila, 25)) ? "SI" : "NO";
                        cliente.terceraEdad = TieneValorServicio(TextoExcel(documento, fila, 26)) ? "SI" : "NO";
                        cliente.tarifaNomina = DecimalExcel(documento, fila, 27);
                        cliente.tarifaDevIva1 = DecimalExcel(documento, fila, 28);
                        cliente.tarifaDevIva2 = DecimalExcel(documento, fila, 29);
                        cliente.tarifaReporte = DecimalExcel(documento, fila, 30);
                        cliente.tarifaConta = DecimalExcel(documento, fila, 31);

                        if (!sociedad)
                            AsignarNombresNaturales(cliente, nombre);

                        cliente.apellidoPaterno = CortarCargaClientes(cliente.apellidoPaterno, 50);
                        cliente.apellidoMaterno = CortarCargaClientes(cliente.apellidoMaterno, 50);
                        cliente.nombre1 = CortarCargaClientes(cliente.nombre1, 50);
                        cliente.nombre2 = CortarCargaClientes(cliente.nombre2, 50);

                        pendientes.Add(new ClienteExcelPendiente
                        {
                            Cliente = cliente,
                            ClaveSri = TextoExcel(documento, fila, 4),
                            ClaveIess = TextoExcel(documento, fila, 5),
                            ClaveMunicipio = TextoExcel(documento, fila, 6),
                            ClaveMinisterio = TextoExcel(documento, fila, 7),
                            ClaveOtros = TextoExcel(documento, fila, 8),
                            Correo = correo,
                            Telefono = telefono,
                            Sociedad = sociedad
                        });
                    }
                    catch (Exception ex)
                    {
                        resultado.Errores++;
                        AgregarDetalleCarga(resultado, "Fila " + fila + ": " + ex.Message);
                    }
                }
            }

            string cadenaConexion = ConfigurationManager.ConnectionStrings["DB_9AE444_facturacionAvConnectionString"].ConnectionString;
            using (SqlConnection conexion = new SqlConnection(cadenaConexion))
            {
                conexion.Open();
                using (SqlTransaction transaccion = conexion.BeginTransaction())
                {
                    try
                    {
                        DataTable clientes = CrearTablaClientesBulk();
                        foreach (ClienteExcelPendiente pendiente in pendientes)
                        {
                            Datos.CLIENTES cliente = pendiente.Cliente;
                            clientes.Rows.Add(
                                DbValue(cliente.nombreRazonSocial),
                                DbValue(cliente.tipoIdentificacion),
                                DbValue(cliente.numeroIdentificacion),
                                DbValue(cliente.direccion),
                                DbValue(cliente.telefonoConvencional),
                                DbValue(cliente.celular),
                                DbValue(cliente.correo),
                                DbValue(cliente.tipo_cliente),
                                DbValue(cliente.estado),
                                DbValue(cliente.fechaIngreso),
                                DbValue(cliente.referencia),
                                DbValue(cliente.representante),
                                DbValue(cliente.fechaDeclaracionSRI),
                                DbValue(cliente.fechaDeclaracionMun),
                                DbValue(cliente.canal),
                                DbValue(cliente.discapacidad),
                                DbValue(cliente.terceraEdad),
                                DbValue(cliente.apellidoPaterno),
                                DbValue(cliente.apellidoMaterno),
                                DbValue(cliente.nombre1),
                                DbValue(cliente.nombre2),
                                DbValue(cliente.personaNatural),
                                DbValue(cliente.actividadContribuyente),
                                DbValue(cliente.grupo),
                                DbValue(cliente.periodicidad),
                                DbValue(cliente.tarifaDevIva1),
                                DbValue(cliente.tarifaConta),
                                DbValue(cliente.tarifaDevIva2),
                                DbValue(cliente.tarifaReporte),
                                DbValue(cliente.tarifaNomina));
                        }

                        resultado.TablasLimpiadas = VaciarDatosClientesExistentes(conexion, transaccion);
                        EjecutarBulk(conexion, transaccion, "CLIENTES", clientes);

                        Dictionary<string, int> idsClientes = ObtenerIdsClientes(conexion, transaccion);
                        DataTable claves = CrearTablaClavesBulk();
                        DataTable correos = CrearTablaCorreosBulk();
                        DataTable telefonos = CrearTablaTelefonosBulk();

                        foreach (ClienteExcelPendiente pendiente in pendientes)
                        {
                            int idCliente;
                            if (!idsClientes.TryGetValue(pendiente.Cliente.numeroIdentificacion, out idCliente))
                                throw new Exception("No se pudo recuperar el ID del cliente " + pendiente.Cliente.numeroIdentificacion + " despues de insertarlo.");

                            AgregarClaveCliente(claves, idCliente, "SRI", pendiente.ClaveSri);
                            AgregarClaveCliente(claves, idCliente, "IESS", pendiente.ClaveIess);
                            AgregarClaveCliente(claves, idCliente, "MUNICIPIO", pendiente.ClaveMunicipio);
                            AgregarClaveCliente(claves, idCliente, "MINISTERIO TRABAJO", pendiente.ClaveMinisterio);
                            AgregarClaveCliente(claves, idCliente, "OTROS", pendiente.ClaveOtros);

                            if (pendiente.Correo != "")
                                correos.Rows.Add(CortarCargaClientes(pendiente.Correo, 150), pendiente.Sociedad ? "sociedad" : "natural", true, idCliente, 0);
                            if (pendiente.Telefono != "")
                                telefonos.Rows.Add(CortarCargaClientes(pendiente.Telefono, 50), "fijo", pendiente.Sociedad ? "sociedad" : "natural", true, idCliente, 0);
                        }

                        EjecutarBulk(conexion, transaccion, "CLIENTEPASSWORD", claves);
                        EjecutarBulk(conexion, transaccion, "GTEMAILPARAM", correos);
                        EjecutarBulk(conexion, transaccion, "GTTELEFONOSPARAM", telefonos);

                        transaccion.Commit();
                        resultado.Insertados = pendientes.Count;
                    }
                    catch
                    {
                        transaccion.Rollback();
                        throw;
                    }
                }
            }

            return resultado;
        }

        string ResumenCargaClientes(ResultadoCargaClientes resultado)
        {
            List<string> lineas = new List<string>();
            lineas.Add("Carga masiva finalizada");
            lineas.Add("Registros leidos: " + resultado.Leidos);
            lineas.Add("Clientes insertados: " + resultado.Insertados);
            lineas.Add("Duplicados omitidos: " + resultado.Duplicados);
            lineas.Add("Errores: " + resultado.Errores);
            lineas.Add("Registros eliminados en limpieza previa: " + resultado.TablasLimpiadas);
            if (resultado.Detalles.Count > 0)
            {
                lineas.Add("");
                lineas.Add("Detalle:");
                lineas.AddRange(resultado.Detalles);
                if (resultado.Detalles.Count == 300)
                    lineas.Add("Se muestran los primeros 300 detalles.");
            }
            return string.Join(Environment.NewLine, lineas.ToArray());
        }

        void MensajeCargaClientes(string texto)
        {
            ScriptManager.RegisterClientScriptBlock(Page, GetType(), "mensajeCargaClientes", "alert('" + texto.Replace("'", "\\'") + "');", true);
        }

        protected void btnCargarClientesExcel_Click(object sender, EventArgs e)
        {
            Server.ScriptTimeout = 900;
            txtResultadoCargaClientes.Text = "";
            if (!UsuarioAdminCargaClientes())
            {
                MensajeCargaClientes("No tiene permisos para ejecutar la carga masiva.");
                return;
            }
            if (!fuClientesExcel.HasFile)
            {
                MensajeCargaClientes("Seleccione el archivo Excel de clientes");
                return;
            }

            string extension = Path.GetExtension(fuClientesExcel.FileName).ToLowerInvariant();
            if (extension != ".xlsm" && extension != ".xlsx" && extension != ".xls")
            {
                MensajeCargaClientes("Solo se permiten archivos Excel .xlsm, .xlsx o .xls");
                return;
            }

            string carpeta = Server.MapPath("~/temporales");
            if (!Directory.Exists(carpeta))
                Directory.CreateDirectory(carpeta);
            string ruta = Path.Combine(carpeta, "clientes_" + Guid.NewGuid().ToString("N") + extension);
            string rutaLectura = Path.Combine(carpeta, "clientes_limpio_" + Guid.NewGuid().ToString("N") + extension);

            try
            {
                fuClientesExcel.SaveAs(ruta);
                SanitizarExcelParaLectura(ruta, rutaLectura);
                ResultadoCargaClientes resultado = ImportarClientesDesdeExcel(rutaLectura);
                txtResultadoCargaClientes.Text = ResumenCargaClientes(resultado);
                MensajeCargaClientes("Carga masiva finalizada. Revise el resumen en pantalla.");
            }
            catch (Exception ex)
            {
                txtResultadoCargaClientes.Text = "No se completo la carga masiva." + Environment.NewLine + ex.Message;
                MensajeCargaClientes("No se completo la carga masiva. Revise el resumen en pantalla.");
            }
            finally
            {
                try
                {
                    if (File.Exists(ruta))
                        File.Delete(ruta);
                    if (File.Exists(rutaLectura))
                        File.Delete(rutaLectura);
                }
                catch
                {
                }
            }
        }
    }
}
