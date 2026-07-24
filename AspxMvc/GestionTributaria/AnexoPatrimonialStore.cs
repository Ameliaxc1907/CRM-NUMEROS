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
    internal sealed class AnexoPatrimonialRegistro
    {
        public string id { get; set; }
        public string categoria { get; set; }
        public string titulo { get; set; }
        public string resumen { get; set; }
        public decimal valor { get; set; }
        public Dictionary<string, string> campos { get; set; }
    }

    internal static class AnexoPatrimonialStore
    {
        private const string NombreConexion = "DB_9AE444_facturacionAvConnectionString";
        private const string NombreTabla = "dbo.GTANEXOPATRIMONIALDETALLE";

        private static JavaScriptSerializer CrearSerializador()
        {
            return new JavaScriptSerializer { MaxJsonLength = int.MaxValue, RecursionLimit = 64 };
        }

        internal static IList<AnexoPatrimonialRegistro> LeerPayload(string json)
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

        internal static bool TablaDisponible(out string error)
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

        internal static string Cargar(int idClienteServicio, out string error)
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

        internal static bool Guardar(int idClienteServicio, int idUsuario, string json, out string error)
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
            return item;
        }

        private static string Limitar(string texto, int longitud)
        {
            texto = texto ?? string.Empty;
            return texto.Length <= longitud ? texto : texto.Substring(0, longitud);
        }
    }
}
