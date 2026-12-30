using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using Telerik.Web.UI;

namespace AspxMvc.Clases
{
    public static class SidebarOrden
    {
        private static readonly string[] RutasServicioCliente =
        {
            "gestiontributaria/inicioserviciocliente.aspx",
            "gestiontributaria/facturacionelectronica.aspx",
            "gestiontributaria/principalflujo.aspx?gestiones=asignada",
            "gestiontributaria/xperticia360.aspx",
            "gestiontributaria/servicioclientecrm.aspx"
        };

        private static SqlConnection Conexion()
        {
            var settings = ConfigurationManager.ConnectionStrings["DB_9AE444_facturacionAvConnectionString"]
                ?? ConfigurationManager.ConnectionStrings["TFacturacionConnectionString1"];
            if (settings == null) throw new ConfigurationErrorsException("No existe una conexión para el sidebar.");
            return new SqlConnection(settings.ConnectionString);
        }

        public static DataTable ObtenerMenus(int perfil)
        {
            SidebarAdministrativo.RegistrarMenus();
            const string query = @";WITH Permitidos AS (
                SELECT M.id, M.padre, M.descripcion, M.tipo, M.url FROM dbo.MENU M
                WHERE @perfil = 1
                   OR EXISTS (SELECT 1 FROM dbo.PERFILES P WHERE P.idMenu=M.id AND P.idPerfil=@perfil)
                   OR EXISTS (SELECT 1 FROM dbo.MENUACCESO A
                              INNER JOIN dbo.Usuario U ON U.usu_secuencial=A.mac_idUser
                              WHERE A.mac_idmenu=M.id AND U.tipoUsuario=@perfil)
                   OR (@perfil IN (2,3) AND UPPER(LTRIM(RTRIM(M.descripcion)))='VENTAS DEVUELTAS')
                   OR UPPER(LTRIM(RTRIM(M.descripcion))) IN ('CLIENTE 360','XPERTICIA 360')
                UNION ALL
                SELECT M.id, M.padre, M.descripcion, M.tipo, M.url FROM dbo.MENU M
                INNER JOIN Permitidos H ON CONVERT(varchar(20),M.id)=LTRIM(RTRIM(H.padre))
            ) SELECT DISTINCT id, padre, descripcion, tipo, url FROM Permitidos OPTION (MAXRECURSION 100)";
            using (var conexion = Conexion())
            using (var comando = new SqlCommand(query, conexion))
            using (var adaptador = new SqlDataAdapter(comando))
            {
                comando.Parameters.Add("@perfil", SqlDbType.Int).Value = perfil;
                var tabla = new DataTable();
                adaptador.Fill(tabla);
                SidebarAdministrativo.NormalizarModulo(tabla);
                PromoverHistorialDevueltas(tabla);
                foreach (DataRow fila in tabla.Select())
                {
                    if (NormalizarRutaMenu(Convert.ToString(fila["url"])).Contains("firmaelectronica.aspx"))
                        tabla.Rows.Remove(fila);
                }
                return tabla;
            }
        }

        public static DataTable FiltrarPorModulo(DataTable menu, string modulo)
        {
            if (menu == null || menu.Rows.Count == 0)
                return menu;

            modulo = (modulo ?? string.Empty).Trim().ToUpperInvariant();
            HashSet<string> rutasPermitidas = null;

            if (modulo == "ANALISIS")
            {
                rutasPermitidas = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
                {
                    "gestiontributaria/principalflujo.aspx",
                    "gestiontributaria/seguimiento.aspx",
                    "gestiontributaria/ordenesdevoluciones.aspx",
                    "gestiontributaria/xperticia360.aspx",
                    "gestiontributaria/liquidaciones.aspx"
                };
                if (AccesoAdministrador.PuedeGestionarNegociaciones)
                {
                    rutasPermitidas.Add("gestiontributaria/notasnegociaciones.aspx");
                }
                if (AccesoAdministrador.Actual)
                {
                    rutasPermitidas.Add("gestiontributaria/liquidaciones.aspx");
                }
            }
            else if (modulo == "COMERCIAL")
            {
                rutasPermitidas = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
                {
                    "gestiontributaria/gtventas.aspx",
                    "gestiontributaria/gtventasedicion.aspx",
                    "gestiontributaria/ventasconsultas.aspx",
                    "gestiontributaria/ventadevoluciones.aspx",
                    "gestiontributaria/gtventas.aspx?modo=devoluciones",
                    "gestiontributaria/principalflujo.aspx?gestiones=asignada",
                    "mantenimientos/clientes.aspx",
                    "gestiontributaria/gtclientesedicion.aspx",
                    "gestiontributaria/clientesreporte.aspx",
                    "gestiontributaria/gtventas.aspx?modo=cotizacion",
                    "gestiontributaria/repositoriocotizaciones.aspx",
                    "gestiontributaria/cotizadormanejocontable.aspx",
                    "gestiontributaria/iniciocoordinador.aspx",
                    "gestiontributaria/crmprospectos.aspx",
                    "gestiontributaria/oportunidades.aspx",
                    "gestiontributaria/oportunidades.aspx?vista=crear",
                    "gestiontributaria/xperticia360.aspx",
                    "gestiontributaria/liquidaciones.aspx"
                };
            }
            else if (modulo == "EXPERTICIA")
            {
                rutasPermitidas = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
                {
                    "gestiontributaria/inicioserviciocliente.aspx",
                    "gestiontributaria/facturacionelectronica.aspx",
                    "gestiontributaria/principalflujo.aspx?gestiones=asignada",
                    "gestiontributaria/servicioclientecrm.aspx",
                    "gestiontributaria/renovaciones.aspx",
                    "gestiontributaria/renovaciones.aspx?vista=consultar",
                    "gestiontributaria/renovaciones.aspx?vista=gestionar",
                    "gestiontributaria/historialdevueltas.aspx",
                    "gestiontributaria/xperticia360.aspx",
                    "gestiontributaria/liquidaciones.aspx"
                };
            }
            else if (modulo == "COBRANZA")
            {
                rutasPermitidas = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
                {
                    "principal.aspx",
                    "gestiontributaria/cobranza/gestioncartera.aspx",
                    "gestiontributaria/cobranza/promesaspago.aspx",
                    "gestiontributaria/cobranza/acuerdospago.aspx",
                    "gestiontributaria/cobranza/recordatorios.aspx",
                    "gestiontributaria/cobranza/estadocuenta.aspx",
                    "gestiontributaria/cobranza/kpiscobranza.aspx",
                    "gestiontributaria/cobranza/bitacoracobranza.aspx",
                    "gestiontributaria/cobranza/registropago.aspx",
                    "gestiontributaria/cobranza/asignacionpagos.aspx",
                    "gestiontributaria/cobranza/reportescobranza.aspx",
                    "gestiontributaria/cobranza/resumenpagos.aspx",
                    "gestiontributaria/xperticia360.aspx",
                    "gestiontributaria/liquidaciones.aspx"
                };
            }

            else if (modulo == "CONTABILIDAD" || modulo == "CONTA")
            {
                rutasPermitidas = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
                {
                    "gestiontributaria/asientoscontables.aspx",
                    "gestiontributaria/configuracionasientos.aspx",
                    "gestiontributaria/reportescontables.aspx",
                    "gestiontributaria/contabilidadpagosliquidaciones.aspx",
                    "gestiontributaria/configuracioncontable.aspx",
                    "gestiontributaria/gtventas.aspx",
                    "gestiontributaria/gtventasedicion.aspx",
                    "gestiontributaria/ventasconsultas.aspx",
                    "gestiontributaria/xperticia360.aspx",
                    "gestiontributaria/liquidaciones.aspx"
                };
            }

            bool esModuloContable = modulo == "CONTABILIDAD" || modulo == "CONTA";

            if (rutasPermitidas == null)
            {
                if (!esModuloContable)
                {
                    for (int i = menu.Rows.Count - 1; i >= 0; i--)
                    {
                        if (EsMenuContable(menu.Rows[i]) || EsRutaContable(NormalizarRutaMenu(Convert.ToString(menu.Rows[i]["url"]))))
                            menu.Rows.RemoveAt(i);
                    }
                }
                return menu;
            }

            rutasPermitidas.Add("gestiontributaria/xperticia360.aspx");
            if (esModuloContable)
            {
                rutasPermitidas.Add("gestiontributaria/asientoscontables.aspx");
                rutasPermitidas.Add("gestiontributaria/configuracionasientos.aspx");
                rutasPermitidas.Add("gestiontributaria/reportescontables.aspx");
                rutasPermitidas.Add("gestiontributaria/configuracioncontable.aspx");
            }
            rutasPermitidas.Add("gestiontributaria/historialdevueltas.aspx");
            rutasPermitidas.Add("gestiontributaria/principalflujo.aspx?gestiones=asignada");
            rutasPermitidas.Add("gestiontributaria/principalflujo.aspx?gestiones="
                + (modulo == "EXPERTICIA" ? "servicio_cliente" : modulo.ToLowerInvariant()));

            HashSet<string> idsPermitidos = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (DataRow fila in menu.Rows)
            {
                string descripcion = Convert.ToString(fila["descripcion"]).Trim();
                bool esSeguimientoClienteRedundante = modulo == "EXPERTICIA"
                    && string.Equals(descripcion, "SEGUIMIENTO CLIENTES", StringComparison.OrdinalIgnoreCase);
                string rutaNorm = NormalizarRutaMenu(Convert.ToString(fila["url"]));
                if (!esSeguimientoClienteRedundante
                    && (rutasPermitidas.Contains(rutaNorm) || (esModuloContable && (EsRutaContable(rutaNorm) || EsMenuContable(fila))) || EsCliente360(fila)))
                    idsPermitidos.Add(Convert.ToString(fila["id"]));
            }

            bool agregoPadre;
            do
            {
                agregoPadre = false;
                foreach (DataRow fila in menu.Rows)
                {
                    string id = Convert.ToString(fila["id"]);
                    if (!idsPermitidos.Contains(id))
                        continue;

                    string padre = Convert.ToString(fila["padre"]).Trim();
                    if (padre.Length > 0 && idsPermitidos.Add(padre))
                        agregoPadre = true;
                }
            }
            while (agregoPadre);

            DataTable filtrado = menu.Clone();
            foreach (DataRow fila in menu.Rows)
            {
                if (idsPermitidos.Contains(Convert.ToString(fila["id"])))
                    filtrado.ImportRow(fila);
            }
            return filtrado;
        }

        private static string NormalizarRutaMenu(string ruta)
        {
            ruta = (ruta ?? string.Empty).Trim().Replace('\\', '/');
            while (ruta.StartsWith("~/", StringComparison.Ordinal) || ruta.StartsWith("/", StringComparison.Ordinal))
                ruta = ruta.StartsWith("~/", StringComparison.Ordinal) ? ruta.Substring(2) : ruta.Substring(1);
            return ruta.ToLowerInvariant();
        }

        public static int PosicionServicioCliente(DataRow fila)
        {
            int posicion = Array.IndexOf(RutasServicioCliente, NormalizarRutaMenu(Convert.ToString(fila["url"])));
            return posicion < 0 ? int.MaxValue : posicion;
        }

        public static void PromoverHistorialDevueltas(DataTable menu)
        {
            foreach (DataRow fila in menu.AsEnumerable().Where(EsHistorialDevueltas).ToList())
            {
                string padre = Convert.ToString(fila["padre"]).Trim();
                fila["padre"] = DBNull.Value;
                fila["descripcion"] = "HISTORIAL DEVUELTAS";
                while (!string.IsNullOrEmpty(padre) && padre != "0")
                {
                    DataRow grupo = menu.AsEnumerable().FirstOrDefault(f => Convert.ToString(f["id"]) == padre);
                    if (grupo == null || !string.IsNullOrWhiteSpace(Convert.ToString(grupo["url"]))
                        || menu.AsEnumerable().Any(f => Convert.ToString(f["padre"]).Trim() == padre))
                        break;
                    padre = Convert.ToString(grupo["padre"]).Trim();
                    menu.Rows.Remove(grupo);
                }
            }
        }

        public static bool EsHistorialDevueltas(DataRow fila)
        {
            return NormalizarRutaMenu(Convert.ToString(fila["url"])) == "gestiontributaria/historialdevueltas.aspx";
        }

        public static void AgruparServicioCliente(DataTable menu)
        {
            DataRow grupo = menu.AsEnumerable().FirstOrDefault(f =>
            {
                string texto = Convert.ToString(f["descripcion"]).Trim();
                return texto.Equals("EXPERTICIA AL CLIENTE", StringComparison.OrdinalIgnoreCase)
                    || texto.Equals("EXPERTICIA AI CLIENTE", StringComparison.OrdinalIgnoreCase)
                    || texto.Equals("SERVICIO AL CLIENTE", StringComparison.OrdinalIgnoreCase);
            });
            if (grupo == null) return;
            grupo["descripcion"] = "SERVICIO AL CLIENTE";
            string[] textos = { "DASHBOARD", "FACTURACIÓN ELECTRÓNICA", "FIRMA ELECTRÓNICA", "VENTAS DEVUELTAS", "CLIENTE 360", "ATENCIÓN CLIENTE" };
            foreach (DataRow fila in menu.Rows)
            {
                if (fila == grupo) continue;
                int posicion = PosicionServicioCliente(fila);
                if (posicion == int.MaxValue) continue;
                fila["padre"] = Convert.ToString(grupo["id"]);
                fila["descripcion"] = textos[posicion];
            }
        }

        public static bool EsCliente360(DataRow fila)
        {
            if (fila == null) return false;
            string id = Convert.ToString(fila["id"]).Trim();
            string descripcion = Convert.ToString(fila["descripcion"]).Trim();
            string url = NormalizarRutaMenu(Convert.ToString(fila["url"]));
            return id == "67"
                || descripcion.Equals("CLIENTE 360", StringComparison.OrdinalIgnoreCase)
                || descripcion.Equals("XPERTICIA 360", StringComparison.OrdinalIgnoreCase)
                || url.Contains("xperticia360.aspx");
        }

        public static void CompletarCliente360(DataTable menu)
        {
            DataRow cliente = menu.AsEnumerable().FirstOrDefault(EsCliente360);
            if (cliente == null)
            {
                using (var conexion = Conexion())
                using (var comando = new SqlCommand(@"SELECT TOP (1) id, padre, descripcion, url FROM dbo.MENU
                    WHERE UPPER(LTRIM(RTRIM(descripcion))) IN ('CLIENTE 360','XPERTICIA 360') ORDER BY id", conexion))
                using (var adaptador = new SqlDataAdapter(comando))
                {
                    var tabla = new DataTable();
                    adaptador.Fill(tabla);
                    if (tabla.Rows.Count == 0) return;
                    cliente = menu.NewRow();
                    foreach (DataColumn columna in tabla.Columns)
                    {
                        if (menu.Columns.Contains(columna.ColumnName))
                            cliente[columna.ColumnName] = tabla.Rows[0][columna.ColumnName];
                    }
                    menu.Rows.Add(cliente);
                }
            }
            cliente["padre"] = DBNull.Value;
            cliente["descripcion"] = "CLIENTE 360";
            cliente["url"] = "~/GestionTributaria/Xperticia360.aspx";
        }

        public static bool EsNotasNegociaciones(DataRow fila)
        {
            string descripcion = Convert.ToString(fila["descripcion"]).Trim();
            string url = Convert.ToString(fila["url"]).Trim();
            return descripcion.Equals("NOTAS Y NEGOCIACIONES", StringComparison.OrdinalIgnoreCase)
                || descripcion.Equals("NEGOCIACIONES", StringComparison.OrdinalIgnoreCase)
                || url.IndexOf("notasnegociaciones", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        public static bool EsLiquidaciones(DataRow fila)
        {
            string descripcion = Convert.ToString(fila["descripcion"]).Trim();
            string urlNorm = NormalizarRutaMenu(Convert.ToString(fila["url"]));
            return descripcion.Equals("LIQUIDACIONES", StringComparison.OrdinalIgnoreCase)
                || urlNorm == "gestiontributaria/liquidaciones.aspx";
        }

        public static void CompletarLiquidaciones(DataTable menu, string modulo = null)
        {
            modulo = (modulo ?? string.Empty).Trim().ToUpperInvariant();
            if (!string.IsNullOrEmpty(modulo) && !modulo.Contains("COBRANZA"))
            {
                for (int i = menu.Rows.Count - 1; i >= 0; i--)
                {
                    if (EsLiquidaciones(menu.Rows[i]))
                        menu.Rows.RemoveAt(i);
                }
                return;
            }

            var sesion = System.Web.HttpContext.Current == null ? null : System.Web.HttpContext.Current.Session;
            bool autorizado = AccesoAdministrador.Actual || (sesion != null && CobranzaAuthorization.PuedeGestionar(sesion));
            if (!autorizado)
            {
                for (int i = menu.Rows.Count - 1; i >= 0; i--)
                {
                    if (EsLiquidaciones(menu.Rows[i]))
                        menu.Rows.RemoveAt(i);
                }
                return;
            }

            DataRow fila = menu.AsEnumerable().FirstOrDefault(EsLiquidaciones);
            if (fila == null)
            {
                using (var conexion = Conexion())
                using (var comando = new SqlCommand(@"SELECT TOP (1) id, padre, descripcion, url FROM dbo.MENU
                    WHERE UPPER(LTRIM(RTRIM(descripcion))) = 'LIQUIDACIONES'
                       OR LOWER(REPLACE(LTRIM(RTRIM(url)),'~/','')) = 'gestiontributaria/liquidaciones.aspx'
                    ORDER BY id", conexion))
                using (var adaptador = new SqlDataAdapter(comando))
                {
                    var tabla = new DataTable();
                    adaptador.Fill(tabla);
                    if (tabla.Rows.Count > 0)
                    {
                        fila = menu.NewRow();
                        foreach (DataColumn columna in tabla.Columns)
                            fila[columna.ColumnName] = tabla.Rows[0][columna.ColumnName];
                        menu.Rows.Add(fila);
                    }
                }
            }

            if (fila != null)
            {
                fila["descripcion"] = "LIQUIDACIONES";
                fila["url"] = "~/GestionTributaria/Liquidaciones.aspx";
            }
        }

        public static void CompletarNotasNegociaciones(DataTable menu, string modulo = null)
        {
            if (menu == null) return;

            if (!AccesoAdministrador.PuedeGestionarNegociaciones)
            {
                for (int i = menu.Rows.Count - 1; i >= 0; i--)
                {
                    if (EsNotasNegociaciones(menu.Rows[i]))
                        menu.Rows.RemoveAt(i);
                }
                return;
            }

            DataRow fila = menu.AsEnumerable().FirstOrDefault(EsNotasNegociaciones);
            if (fila == null)
            {
                using (var conexion = Conexion())
                using (var comando = new SqlCommand(@"SELECT TOP (1) id, padre, descripcion, url FROM dbo.MENU
                    WHERE UPPER(LTRIM(RTRIM(descripcion))) IN ('NOTAS Y NEGOCIACIONES', 'NEGOCIACIONES')
                       OR LOWER(REPLACE(LTRIM(RTRIM(url)),'~/','')) = 'gestiontributaria/notasnegociaciones.aspx'
                    ORDER BY id", conexion))
                using (var adaptador = new SqlDataAdapter(comando))
                {
                    var tabla = new DataTable();
                    adaptador.Fill(tabla);
                    if (tabla.Rows.Count > 0)
                    {
                        fila = menu.NewRow();
                        foreach (DataColumn columna in tabla.Columns)
                            fila[columna.ColumnName] = tabla.Rows[0][columna.ColumnName];
                        menu.Rows.Add(fila);
                    }
                }
            }

            if (fila != null)
            {
                fila["padre"] = DBNull.Value;
                fila["descripcion"] = "Negociaciones";
                fila["url"] = "~/GestionTributaria/NotasNegociaciones.aspx";
            }
        }

        public static Dictionary<int, int> ObtenerOrden(int perfil)
        {
            using (var conexion = Conexion())
            using (var comando = new SqlCommand(@"IF OBJECT_ID('dbo.SidebarOrdenPerfil','U') IS NOT NULL
                SELECT IdMenu, Posicion FROM dbo.SidebarOrdenPerfil WHERE IdPerfil=@perfil", conexion))
            {
                comando.Parameters.Add("@perfil", SqlDbType.Int).Value = perfil;
                conexion.Open();
                var orden = new Dictionary<int, int>();
                using (var lector = comando.ExecuteReader())
                    while (lector.Read()) orden.Add(lector.GetInt32(0), lector.GetInt32(1));
                return orden;
            }
        }

        public static void Guardar(int perfil, IList<int> ids, bool restaurar)
        {
            using (var conexion = Conexion())
            {
                conexion.Open();
                using (var transaccion = conexion.BeginTransaction())
                {
                    for (int i = 0; i < ids.Count; i++)
                    {
                        using (var comando = new SqlCommand(@"DELETE FROM dbo.SidebarOrdenPerfil WHERE IdPerfil=@perfil AND IdMenu=@menu;
                            IF @restaurar=0 INSERT dbo.SidebarOrdenPerfil (IdPerfil,IdMenu,Posicion) VALUES (@perfil,@menu,@posicion);", conexion, transaccion))
                        {
                            comando.Parameters.Add("@perfil", SqlDbType.Int).Value = perfil;
                            comando.Parameters.Add("@menu", SqlDbType.Int).Value = ids[i];
                            comando.Parameters.Add("@posicion", SqlDbType.Int).Value = i;
                            comando.Parameters.Add("@restaurar", SqlDbType.Bit).Value = restaurar;
                            comando.ExecuteNonQuery();
                        }
                    }
                    transaccion.Commit();
                }
            }
        }

        public static void Aplicar(RadMenuItemCollection items, int perfil)
        {
            AplicarGrupo(items, ObtenerOrden(perfil));
        }

        private static string NormalizarRutaSinEmbedded(string ruta)
        {
            string norm = NormalizarRutaMenu(ruta);
            int q = norm.IndexOf('?');
            if (q < 0) return norm;

            string path = norm.Substring(0, q);
            var kept = norm.Substring(q + 1)
                .Split(new[] { '&' }, StringSplitOptions.RemoveEmptyEntries)
                .Where(p => !p.Equals("embedded=1", StringComparison.OrdinalIgnoreCase)
                         && !p.Equals("popup=1", StringComparison.OrdinalIgnoreCase))
                .ToArray();
            return kept.Length == 0 ? path : path + "?" + string.Join("&", kept);
        }

        private static readonly HashSet<string> CategoriasRenovacionesRetiradas =
            new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "general",
                "iva",
                "renta",
                "nomina",
                "iva_tercera_edad",
                "iva_discapacidad"
            };

        private static bool EsRutaRenovacionRetirada(string ruta)
        {
            string norm = NormalizarRutaSinEmbedded(ruta);
            int q = norm.IndexOf('?');
            if (q < 0) return false;

            string path = norm.Substring(0, q);
            if (!string.Equals(path, "gestiontributaria/renovaciones.aspx", StringComparison.OrdinalIgnoreCase))
                return false;

            var parametros = System.Web.HttpUtility.ParseQueryString(norm.Substring(q + 1));
            string categoria = (parametros["categoria"] ?? string.Empty).Trim();
            return CategoriasRenovacionesRetiradas.Contains(categoria);
        }

        public static void OrdenarRenovaciones(RadMenuItemCollection items, string modulo)
        {
            var renovaciones = items.Cast<RadMenuItem>().FirstOrDefault(item =>
                NormalizarRutaSinEmbedded(item.NavigateUrl) == "gestiontributaria/renovaciones.aspx"
                || string.Equals(item.Text.Trim(), "RENOVACIONES", StringComparison.OrdinalIgnoreCase)
                || string.Equals(item.Text.Trim(), "SERVICIOS RECURRENTES", StringComparison.OrdinalIgnoreCase));
            if (renovaciones == null) return;

            string[] rutas = {
                "gestiontributaria/renovaciones.aspx?vista=consultar",
                "gestiontributaria/renovaciones.aspx?vista=gestionar"
            };
            // Eliminar exclusivamente las seis rutas antiguas RENOLD, conservando cualquier otro submenú legítimo.
            foreach (var anterior in renovaciones.Items.Cast<RadMenuItem>().Where(item => EsRutaRenovacionRetirada(item.NavigateUrl)).ToList())
                renovaciones.Items.Remove(anterior);
            if (renovaciones.Items.Count > 0)
                renovaciones.NavigateUrl = string.Empty;

            Dictionary<int, int> orden = null;
            var sesion = System.Web.HttpContext.Current == null ? null : System.Web.HttpContext.Current.Session;
            int perfil;
            if (sesion != null && int.TryParse(Convert.ToString(sesion["tipouser"]), out perfil))
                orden = ObtenerOrden(perfil);

            bool hijosConOrdenPersonalizado = orden != null && renovaciones.Items.Cast<RadMenuItem>().Any(item =>
            {
                int idHijo;
                return int.TryParse(item.Value, out idHijo) && orden.ContainsKey(idHijo);
            });
            if (!hijosConOrdenPersonalizado)
            {
                var hijos = renovaciones.Items.Cast<RadMenuItem>().OrderBy(item =>
                {
                    int posicion = Array.IndexOf(rutas, NormalizarRutaSinEmbedded(item.NavigateUrl));
                    return posicion < 0 ? int.MaxValue : posicion;
                }).ToList();
                foreach (var hijo in hijos) renovaciones.Items.Remove(hijo);
                foreach (var hijo in hijos) renovaciones.Items.Add(hijo);
            }

            var servicioCliente = items.Cast<RadMenuItem>().FirstOrDefault(item =>
                new[] { "SERVICIO AL CLIENTE", "EXPERTICIA AL CLIENTE", "EXPERTICIA AI CLIENTE" }
                    .Contains(item.Text.Trim(), StringComparer.OrdinalIgnoreCase));
            if (servicioCliente == null) return;

            bool raizConOrdenPersonalizado = orden != null && items.Cast<RadMenuItem>().Any(item =>
            {
                int idItem;
                return int.TryParse(item.Value, out idItem) && orden.ContainsKey(idItem);
            });
            if (raizConOrdenPersonalizado) return;

            items.Remove(renovaciones);
            int indiceDestino = items.IndexOf(servicioCliente) + 1;
            items.Insert(indiceDestino, renovaciones);
        }

        private static void AplicarGrupo(RadMenuItemCollection items, Dictionary<int, int> orden)
        {
            var actuales = items.Cast<RadMenuItem>().ToList();
            var ordenados = actuales.OrderBy(item =>
            {
                int id, posicion;
                return int.TryParse(item.Value, out id) && orden.TryGetValue(id, out posicion) ? posicion : int.MaxValue;
            }).ToList();
            if (!actuales.SequenceEqual(ordenados))
            {
                foreach (var item in actuales) items.Remove(item);
                foreach (var item in ordenados) items.Add(item);
            }
            foreach (var item in ordenados) AplicarGrupo(item.Items, orden);
        }

        public static bool EsRutaContable(string ruta)
        {
            ruta = NormalizarRutaMenu(ruta);
            return ruta == "gestiontributaria/asientoscontables.aspx"
                || ruta == "gestiontributaria/configuracionasientos.aspx"
                || ruta == "gestiontributaria/reportescontables.aspx"
                || ruta == "gestiontributaria/contabilidadpagosliquidaciones.aspx"
                || ruta == "gestiontributaria/configuracioncontable.aspx";
        }

        public static bool EsMenuContable(DataRow fila)
        {
            if (fila == null) return false;
            string id = Convert.ToString(fila["id"]).Trim();
            string padre = Convert.ToString(fila["padre"]).Trim();
            string desc = Convert.ToString(fila["descripcion"]).Trim().ToUpperInvariant();
            string url = Convert.ToString(fila["url"]);
            string tipo = Convert.ToString(fila.Table.Columns.Contains("tipo") ? fila["tipo"] : string.Empty).Trim().ToUpperInvariant();
            return id == "102" || id == "103" || id == "104" || id == "105" || padre == "102"
                || padre == "41"
                || desc == "CONTABILIDAD" || desc == "ASIENTOS CONTABLES" || desc == "ASIENTOS AUTOMATICOS"
                || desc == "REPORTES CONTABLES" || desc == "PAGO LIQUIDACIONES" || desc == "PAGOS LIQUIDACIONES IVA"
                || desc == "CONFIGURACION CONTABLE" || desc == "CONFIGURACIÓN CONTABLE"
                || EsRutaContable(url)
                || tipo == "CONTA" || tipo == "CONTABILIDAD";
        }

        public static bool ExisteRutaEnMenu(string rutaRelativa)
        {
            string norm = NormalizarRutaMenu(rutaRelativa);
            if (string.IsNullOrEmpty(norm)) return false;
            using (var conexion = Conexion())
            using (var comando = new SqlCommand(@"SELECT TOP (1) 1 FROM dbo.MENU
                WHERE LOWER(REPLACE(LTRIM(RTRIM(ISNULL(url, ''))), '~/', '')) LIKE @ruta + '%';", conexion))
            {
                comando.Parameters.Add("@ruta", SqlDbType.VarChar, 200).Value = norm;
                conexion.Open();
                return comando.ExecuteScalar() != null;
            }
        }

        public static string ObtenerFirmaMenu()
        {
            using (var conexion = Conexion())
            using (var comando = new SqlCommand("SELECT CONVERT(varchar(20), COUNT(*)) + ':' + CONVERT(varchar(20), ISNULL(MAX(id), 0)) FROM dbo.MENU;", conexion))
            {
                conexion.Open();
                return Convert.ToString(comando.ExecuteScalar() ?? "0:0");
            }
        }
}
}
