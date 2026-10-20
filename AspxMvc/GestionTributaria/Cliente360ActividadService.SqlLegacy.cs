using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Reflection;
using System.Text.RegularExpressions;

namespace AspxMvc
{
    internal static partial class Cliente360ActividadService
    {
        internal sealed class CambioSqlCliente
        {
            internal readonly List<int> Clientes = new List<int>();
            internal string Accion;
            internal int Registro;
        }

        internal static CambioSqlCliente PrepararComando(SqlCommand comando)
        {
            try
            {
                var tabla = Regex.Match(comando.CommandText, @"^\s*(UPDATE|DELETE\s+FROM)\s+(?:\[?dbo\]?\.)?\[?(\w+)\]?\s", RegexOptions.IgnoreCase);
                var clave = Regex.Match(comando.CommandText, @"\bWHERE\s+(?:\w+\.)?\[?(sec|codCliente|idCliente|idServicio|idMovimiento)\]?\s*=\s*(@\w+|\d+)\b", RegexOptions.IgnoreCase);
                if (!tabla.Success || !clave.Success) return null;
                string nombre = tabla.Groups[2].Value.ToUpperInvariant();
                if (!Etiquetas.ContainsKey(nombre)) return null;
                var tipo = typeof(Datos.CLIENTES).Assembly.GetType("AspxMvc.Datos." + nombre);
                if (tipo == null) return null;
                var columna = tipo.GetProperty(clave.Groups[1].Value, BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);
                if (columna == null) return null;
                object valor = clave.Groups[2].Value;
                if (Convert.ToString(valor, CultureInfo.InvariantCulture).StartsWith("@", StringComparison.Ordinal))
                {
                    if (!comando.Parameters.Contains((string)valor)) return null;
                    valor = comando.Parameters[(string)valor].Value;
                }
                int id;
                if (!int.TryParse(Convert.ToString(valor, CultureInfo.InvariantCulture), out id) || id <= 0) return null;
                string consulta;
                var propiedad = tipo.GetProperty(nombre == "CLIENTES" ? "codCliente" : "idCliente");
                if (propiedad != null && (propiedad.PropertyType == typeof(int) || propiedad.PropertyType == typeof(int?)))
                    consulta = "SELECT DISTINCT ISNULL(T.[" + propiedad.Name + "],0) FROM dbo.[" + nombre + "] T WHERE T.[" + columna.Name + "]=@id";
                else if (nombre == "GTFLUJOESTADO")
                    consulta = "SELECT DISTINCT ISNULL(V.idCliente,0) FROM dbo.GTFLUJOESTADO T INNER JOIN dbo.GTCLIENTESSERVICIOS V ON V.sec=T.idServicioFlujo WHERE T.[" + columna.Name + "]=@id";
                else return null;
                var cambio = new CambioSqlCliente
                {
                    Accion = (tabla.Groups[1].Value.StartsWith("DELETE", StringComparison.OrdinalIgnoreCase) ? "Eliminación de " : "Actualización de ") + Etiquetas[nombre],
                    Registro = id
                };
                using (var consultaCliente = new SqlCommand(consulta, comando.Connection, comando.Transaction))
                {
                    consultaCliente.Parameters.Add("@id", SqlDbType.Int).Value = id;
                    using (var lector = consultaCliente.ExecuteReader())
                        while (lector.Read()) { int cliente = lector.GetInt32(0); if (cliente > 0) cambio.Clientes.Add(cliente); }
                }
                return cambio;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceWarning("Cliente 360: no se pudo resolver el cambio SQL ({0}).", ex.GetType().Name);
                return null;
            }
        }

        internal static void RegistrarComando(SqlCommand comando, CambioSqlCliente cambio, int afectados)
        {
            if (cambio == null || afectados <= 0) return;
            foreach (int cliente in cambio.Clientes)
                Registrar(comando.Connection, comando.Transaction, cliente, UsuarioActual(), cambio.Accion,
                    "Registro #" + cambio.Registro.ToString(CultureInfo.InvariantCulture) + ".");
        }
    }
}
