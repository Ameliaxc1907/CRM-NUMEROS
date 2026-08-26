using System;
using System.Data;
using System.Data.SqlClient;

class Program {
    static void Main() {
        string connStr = "Data Source=DESKTOP-4M8P9C5\SQLEXPRESS;Initial Catalog=sacesores;User ID=sa;Password=123456";
        using(var conn = new SqlConnection(connStr)) {
            conn.Open();
            var cmd = new SqlCommand("SELECT IdDocumentoCartera, NumeroDocumento, SaldoPendiente, OrigenDocumento, IdOrigen FROM CobranzaDocumento WHERE IdCliente = 5398", conn);
            using(var reader = cmd.ExecuteReader()) {
                while(reader.Read()) {
                    Console.WriteLine("Id: " + reader[0] + " Num: " + reader[1] + " Saldo: " + reader[2] + " Origen: " + reader[3] + " IdOrigen: " + reader[4]);
                }
            }
        }
    }
}
