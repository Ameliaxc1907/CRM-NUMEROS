using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;

namespace AspxMvc.Tests
{
    class Program
    {
        static void Main(string[] args)
        {
            Console.WriteLine("Probando ConsultarClientes con identificacion = 0999999003001...");
            string nombreCliente = "";
            string identificacion = "0999999003001";
            string estado = "";

            var filtros = new List<string>();
            var parametros = new List<SqlParameter>();

            if (!string.IsNullOrWhiteSpace(nombreCliente))
            {
                filtros.Add("CLIENTES.nombreRazonSocial LIKE @nombreCliente");
                parametros.Add(new SqlParameter("@nombreCliente", "%" + nombreCliente + "%"));
            }

            if (!string.IsNullOrWhiteSpace(identificacion))
            {
                filtros.Add("CLIENTES.numeroIdentificacion LIKE @identificacion");
                parametros.Add(new SqlParameter("@identificacion", "%" + identificacion + "%"));
            }

            if (estado == "A" || estado == "I")
            {
                filtros.Add("CLIENTES.estado = @estado");
                parametros.Add(new SqlParameter("@estado", estado));
            }

            string filtrosConsulta = filtros.Count == 0 ? string.Empty : " AND " + string.Join(" AND ", filtros);

            Clases.sqlMetodos sql = new Clases.sqlMetodos();
            DataSet resultado = sql.EjecutarConsulta("SELECT CLIENTES.codCliente,nombreRazonSocial as CLIENTE, CLIENTES.numeroIdentificacion, ISNULL((SELECT TOP 1 descripcion FROM GTTELEFONOSPARAM WHERE GTTELEFONOSPARAM.idCliente = CLIENTES.codCliente and estado = 'true' ORDER BY sec), '') as telefono,"
                        + " GTPUNTOVENTAPARAM.descripcion, tipocliente.tcl_descripcion, CLIENTES.fechaIngreso,"
                        + " CASE WHEN CLIENTES.estado = 'A' THEN 'Activo' ELSE 'Inactivo' END AS estado,"
                        + " CASE WHEN CLIENTES.estado = 'A' THEN 'status-chip status-chip-active' ELSE 'status-chip status-chip-inactive' END AS estadoCss,"
                        + " CLIENTES.grupo, (select count(sec) from GTCLIENTEPERIODSERV where GTCLIENTEPERIODSERV.idCliente = CLIENTES.codCliente and estado = 'true') as serviciosActivos,"
                        + " (select count(sec) from GTCLIENTESSERVICIOS where GTCLIENTESSERVICIOS.idCliente = CLIENTES.codCliente and estado <> 'ELIMINADO' and ISNULL(estadoAprobado,'') <> 'APROBADO') as pendientesCliente,"
                        + " ISNULL((select sum(total) from GTCLIENTESSERVICIOS where GTCLIENTESSERVICIOS.idCliente = CLIENTES.codCliente and estado <> 'ELIMINADO'), 0) as valorCliente,"
                        + " VENDEDOR.nombre AS VENDEDOR, ISNULL"
                        + " ((SELECT Usuario.usu_nombre"
                        + " FROM GTEJECUTIVOCUENTA INNER JOIN"
                        + " Usuario ON GTEJECUTIVOCUENTA.idUsuario = Usuario.usu_secuencial"
                        + " WHERE(GTEJECUTIVOCUENTA.idEjecutivoCuenta = CLIENTES.idEjecutivoCuenta)), '') AS ejecutivoCuenta,"
                        + " fechaDeclaracionSRI, fechaDeclaracionMun FROM CLIENTES LEFT OUTER JOIN"
                        + " GTPUNTOVENTAPARAM ON GTPUNTOVENTAPARAM.idPuntoVenta = CLIENTES.origen LEFT OUTER JOIN"
                        + " VENDEDOR ON CLIENTES.idVendedor = VENDEDOR.sec LEFT OUTER JOIN"
                        + " TIPOCLIENTE ON CLIENTES.tipo_cliente = TIPOCLIENTE.tcl_sec WHERE CLIENTES.codCliente > 0"
                        + filtrosConsulta
                        + " ORDER BY CLIENTES.fechaIngreso DESC", parametros.Count == 0 ? null : parametros.ToArray());

            if (resultado == null || resultado.Tables.Count == 0)
            {
                Console.WriteLine("Resultado nulo o sin tablas. Error: " + sql.MensajeError);
            }
            else
            {
                DataTable dt = resultado.Tables[0];
                Console.WriteLine("Filas devueltas: " + dt.Rows.Count);
                foreach (DataRow row in dt.Rows)
                {
                    Console.WriteLine("codCliente: " + row["codCliente"] + " | CLIENTE: " + row["CLIENTE"] + " | RUC: " + row["numeroIdentificacion"] + " | estado: " + row["estado"]);
                }
            }
        }
    }
}
