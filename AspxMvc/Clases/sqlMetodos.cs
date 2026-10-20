using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Text;
using System.Xml;
namespace AspxMvc.Clases
{
    public class sqlMetodos
    {
        private const string NombreCadenaPrincipal = "DB_9AE444_facturacionAvConnectionString";
        private const string NombreCadenaAlterna = "TFacturacionConnectionString1";
        valida v = new valida();
        private string CadenaConexion;
        private string _MensajeError;
        public static int porcentajeIva = 4;
        public static string tarifa = "15.00";
        public string MensajeError
        {
            get
            {
                return _MensajeError;
            }
        }
        public void conectarse()
        {
            ConnectionStringSettings configuracion = ConfigurationManager.ConnectionStrings[NombreCadenaPrincipal]
                ?? ConfigurationManager.ConnectionStrings[NombreCadenaAlterna];

            if (configuracion == null || string.IsNullOrWhiteSpace(configuracion.ConnectionString))
                throw new ConfigurationErrorsException("No se ha configurado una cadena de conexión para la aplicación.");

            CadenaConexion = configuracion.ConnectionString;
        }
        public DataSet EjecutarConsulta(string Consulta, SqlParameter[] Parametros)
        {
            SqlCommand cmdDato = new SqlCommand();
            conectarse();
            if (Parametros != null)
            {
                foreach (SqlParameter Parametro in Parametros)
                {
                    cmdDato.Parameters.Add(Parametro);
                }
            }

            DataSet dsResultado = new DataSet();
            using (SqlConnection cnServidor = new SqlConnection(CadenaConexion))
            { //el using permite mantener con vida al objeto solo en este bloque, es decir antes del [ª0000ª]
                try
                {
                    cnServidor.Open();
                    //cmdDato.CommandTimeout = 600; //en el caso de necesitar mas tiempo de consulta en base de datos
                }
                catch (SqlException ex)
                { //este me da informacion del propio SQL
                    _MensajeError = ex.Message;
                    dsResultado = new DataSet();
                    dsResultado.Tables.Add(new DataTable());
                }
                catch (Exception ex)
                {
                    _MensajeError = ex.Message;
                    dsResultado = new DataSet();
                    dsResultado.Tables.Add(new DataTable());
                }

                using (SqlDataAdapter daDatos = new SqlDataAdapter(Consulta, cnServidor))
                {
                    try
                    {
                        cmdDato.CommandTimeout = 600;
                        cmdDato.Connection = cnServidor;
                        cmdDato.CommandText = Consulta;
                        daDatos.SelectCommand = cmdDato;
                        var actividad = Cliente360ActividadService.PrepararComando(cmdDato);
                        if (actividad != null && System.Text.RegularExpressions.Regex.IsMatch(Consulta,
                            @"\bWHERE\s+\[?(sec|codCliente|idCliente|idServicio|idMovimiento)\]?\s*=\s*(@\w+|\d+)\s*;?\s*$",
                            System.Text.RegularExpressions.RegexOptions.IgnoreCase))
                        {
                            int afectados = cmdDato.ExecuteNonQuery();
                            Cliente360ActividadService.RegistrarComando(cmdDato, actividad, afectados);
                        }
                        else daDatos.Fill(dsResultado);
                    }
                    catch (SqlException ex)
                    { //este me da informacion del propio SQL
                        _MensajeError = ex.Message;
                        dsResultado = new DataSet();
                        dsResultado.Tables.Add(new DataTable());
                    }
                    catch (Exception ex)
                    {
                        _MensajeError = ex.Message;
                        dsResultado = new DataSet();
                        dsResultado.Tables.Add(new DataTable());
                    }
                    finally
                    {
                        cnServidor.Close();
                    }
                }
            }

            cmdDato = null;
            return dsResultado;

        }
        public int EjecutarComando(string Consulta, SqlParameter[] Parametros)
        { //devuelve <0 cuando es error, o 0> cuando esta ok
            //aqui vamos a tener los insert,update,delete
            int resultado = 0;
            SqlCommand cmdDato = new SqlCommand();

            conectarse();

            if (Parametros != null)
            {
                foreach (SqlParameter Parametro in Parametros)
                {
                    cmdDato.Parameters.Add(Parametro);
                }
            }

            using (SqlConnection cnServidor = new SqlConnection(CadenaConexion))
            {
                try
                {
                    cnServidor.Open();
                    cmdDato.Connection = cnServidor;
                    cmdDato.CommandText = Consulta;
                    //cmdDato.CommandTimeout = 600;//en el caso de necesitar mas tiempo de consulta en base de datos
                    try
                    {
                        var actividad = Cliente360ActividadService.PrepararComando(cmdDato);
                        resultado = cmdDato.ExecuteNonQuery(); //devuelve 1 si el qry is OK o -1 si esta mal
                        Cliente360ActividadService.RegistrarComando(cmdDato, actividad, resultado);
                    }
                    catch (SqlException ex)
                    {
                        _MensajeError = ex.Message;
                        resultado = -1;
                    }
                    catch (Exception ex)
                    {
                        _MensajeError = ex.Message;
                        resultado = -1;
                    }
                    finally
                    {
                        cnServidor.Close();
                    }

                }
                catch (SqlException ex)
                {
                    _MensajeError = ex.Message;
                    resultado = -1;
                }
                catch (Exception ex)
                {
                    _MensajeError = ex.Message;
                    resultado = -1;
                }
            }
            cmdDato = null;
            return resultado;
        }

        public string creaXmlCliente(string autorizacion, string fecha, string estado, string ambiente, string path, string pathGuarda)
        {
            try
            {
                XmlDocument doc = new XmlDocument();
                doc.Load(path);
                StringBuilder sb = new StringBuilder();
                sb.Append("<?xml version=\"1.0\" encoding=\"UTF-8\"?>\r\n");
                sb.Append("<autorizacion>\r\n");
                sb.Append("<estado>" + estado + "</estado>\r\n");
                sb.Append("<numeroAutorizacion>" + autorizacion + "</numeroAutorizacion>\r\n");
                sb.Append("<fechaAutorizacion>" + fecha + "</fechaAutorizacion>\r\n");
                sb.Append("<ambiente>" + ambiente + "</ambiente>\r\n");
                sb.Append("<comprobante>\r\n");
                sb.Append("<![CDATA[" + doc.InnerXml + "]]>");
                sb.Append("</comprobante>\r\n");
                sb.Append("</autorizacion>");
                System.IO.StreamWriter file = new System.IO.StreamWriter(pathGuarda);
                file.WriteLine(sb.ToString());
                file.Close();
                return "ok";
            }
            catch (Exception)
            {
                return "error";
                throw;
            }


        }
        public string retornaAmbiente(int idEmpresa)
        {
            Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities();

            string ambiente = "1";
            Datos.EMISOR e = new Datos.EMISOR();
            e = db.EMISOR.Single(a => a.idEmpresa == idEmpresa);

            ambiente = e.TIPO_AMBIENTE;
            return ambiente;
        }


        public int grabaKardex(string tipoMovimiento, int numDocumento, int idProducto, int cantidad, DateTime fecha,
           decimal precio, decimal costo, int saldo, int idSucursal, int idBodega, int idUsuario, string codigoBarras,
           DateTime? fechaCaduca, string obs, string IngresoEgreso, bool vendido, decimal costopromedio, int idProveedor,
           int cantidadSalida, decimal costoSalida, decimal costoTotal, decimal costoTotalSalida, decimal saldoCosto, decimal saldoTotalCosto, string tipo, string serie, string lote, int idEmpresa, int idKardex)
        {
            try
            {
                sqlMetodos sql = new sqlMetodos();

                Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities();
                Datos.PRODUCTOKARDEX k = new Datos.PRODUCTOKARDEX();
                k.tipoMovimiento = tipoMovimiento;
                k.numDocumento = numDocumento;
                k.idProducto = idProducto;
                if (IngresoEgreso == "DEVENTRADA")
                    k.cantidad = cantidad * -1;
                else
                    k.cantidad = cantidad;
                k.fecha = fecha;
                k.precio = precio;
                k.costo = costo;
                k.saldo = saldo;
                k.idSucursal = idSucursal;
                k.idBodega = idBodega;
                k.idUsuario = idUsuario;
                k.codBarras = codigoBarras;
                k.fechaCaduca = fechaCaduca;
                k.observacion = obs;
                k.ingresoEgreso = IngresoEgreso;
                if (IngresoEgreso == "DEVENTRADA" || IngresoEgreso == "ENTRADA")
                {
                    if (costo == 0)
                    {
                        k.vendido = false;
                    }
                    else
                    {
                        k.vendido = true;
                    }
                }
                else
                {
                    k.vendido = true;
                }
                k.costoPromedio = costopromedio;
                k.idProveedor = idProveedor;
                if (IngresoEgreso == "DEVSALIDA")
                {
                    k.cantidadSalida = cantidadSalida * -1;
                }
                else
                {
                    k.cantidadSalida = cantidadSalida;
                }

                k.costoSalida = costoSalida;
                k.costoTotal = costoTotal;
                k.costoTotalSalida = costoTotalSalida;
                k.saldoCosto = saldoCosto;
                k.saldoTotalCosto = saldoTotalCosto;
                k.serie = serie;
                if (IngresoEgreso == "DEVENTRADA" || IngresoEgreso == "DEVSALIDA")
                    k.saldoIndividual = 0;
                else
                    k.saldoIndividual = cantidad;
                k.lote = lote;
                k.idEmpresa = idEmpresa;
                k.idKardex = idKardex;
                db.PRODUCTOKARDEX.Add(k);
                db.SaveChanges();
                return k.sec;
            }
            catch
            {
                return 0;
            }
            //aqui actualizar stock

        }

        public int? devuelveTotalProd(int idProd, int idSuc, int idBodega)
        {
            valida v = new valida();
            try
            {
                Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities();
                //sin tomar en cuenta los ingresos y egresos con valor 0
                //int? total = db.PRODUCTOKARDEX.Where(a => a.idProducto == idProd && a.idSucursal == idSuc && a.costo > 0).Sum(a => a.cantidad);
                //int? totalSalida = db.PRODUCTOKARDEX.Where(a => a.idProducto == idProd && a.idSucursal == idSuc && a.costoSalida > 0).Sum(a => a.cantidadSalida);
                //tomando en cuenta todos los ingresos y egresos
                int? total = db.PRODUCTOKARDEX.Where(a => a.idProducto == idProd && a.idSucursal == idSuc && a.idBodega == idBodega).Sum(a => a.cantidad);
                int? totalSalida = db.PRODUCTOKARDEX.Where(a => a.idProducto == idProd && a.idSucursal == idSuc && a.idBodega == idBodega).Sum(a => a.cantidadSalida);
                return v.validaNumInt(total.ToString()) - v.validaNumInt(totalSalida.ToString());
            }
            catch
            {

                return 0;
            }

        }
        public decimal? devuelveCostoKardex(int idProd, int idSuc, int idUbicacion, int idbodega)
        {
            try
            {
                Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities();
                //sin tomar en cuenta costo cero
                //int? k = db.PRODUCTOKARDEX.Where(a => a.idProducto == idProd && a.idSucursal == idSuc && (a.costo > 0 || a.costoSalida > 0)).Max(a => a.sec);
                //Datos.PRODUCTOKARDEX max = db.PRODUCTOKARDEX.Single(a => a.sec == k);
                //tomando encuenta todos
                int? k = db.PRODUCTOKARDEX.Where(a => a.idProducto == idProd && a.idSucursal == idSuc && a.idBodega == idbodega).Max(a => a.sec);
                Datos.PRODUCTOKARDEX max = db.PRODUCTOKARDEX.Single(a => a.sec == k);
                return max.saldoCosto;
            }
            catch
            {

                return 0;
            }

        }
        public string devuelveBarras(int idProd, int idSuc, int idUbicacion)
        {
            try
            {
                Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities();

                var k = db.PRODUCTOKARDEX.Where(a => a.idProducto == idProd && a.idSucursal == idSuc && a.costo > 0 && a.codBarras != "").OrderByDescending(a => a.sec).Take(1);
                foreach (var i in k)
                {
                    return i.codBarras;
                }
                return "";
            }
            catch
            {

                return "";
            }

        }
        public decimal? devuelveCostoPromedio(int idProd, int idSuc, int idUbicacion, int idBodega)
        {
            try
            {
                Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities();
                //sin tomar en cuenta los productos con costo 0
                //int? k = db.PRODUCTOKARDEX.Where(a => a.idProducto == idProd && a.idSucursal == idSuc && (a.costo > 0 || a.costoSalida > 0)).Max(a => a.sec);
                //tomando en cuenta todos los productos
                int? k = db.PRODUCTOKARDEX.Where(a => a.idProducto == idProd && a.idSucursal == idSuc && a.idBodega == idBodega).Max(a => a.sec);
                Datos.PRODUCTOKARDEX max = db.PRODUCTOKARDEX.Single(a => a.sec == k);

                return max.costoPromedio;
            }
            catch
            {

                return 0;
            }

        }


        public string devuelveTipoValoracion(int idProd)
        {
            Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities();
            Datos.PRODUCTO c = new Datos.PRODUCTO();
            Datos.PRODUCTOTIPO t = new Datos.PRODUCTOTIPO();
            c = db.PRODUCTO.Single(a => a.CODIGO == idProd);
            t = db.PRODUCTOTIPO.Single(a => a.idTipoProducto == c.idClasificacion);
            return t.valoracionInventario;
        }
        public List<Datos.PRODUCTOKARDEX> devuelveCostoDoc(int idProd, int idSuc, int idUbicacion, string serie, int numDoc, int prov)
        {
            try
            {
                Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities();

                var k = db.PRODUCTOKARDEX.Where(a => a.idProducto == idProd && a.idSucursal == idSuc && a.serie == serie && a.numDocumento == numDoc && a.idProveedor == prov && a.ingresoEgreso == "ENTRADA").ToList();

                return k;
            }
            catch
            {

                return null;
            }

        }
        public List<Datos.PRODUCTOKARDEX> devuelveCostoDocSalida(int idProd, int idSuc, int idUbicacion, string serie, int numDoc)
        {
            try
            {
                Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities();

                var k = db.PRODUCTOKARDEX.Where(a => a.idProducto == idProd && a.idSucursal == idSuc && a.serie == serie && a.numDocumento == numDoc && a.ingresoEgreso == "SALIDA").ToList();

                return k;
            }
            catch
            {

                return null;
            }

        }
        public Boolean ValidaIngresoAspx(string path, int iduser)
        {

            Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities();
            var lista = from m in db.MENU
                        join a in db.MENUACCESO
                        on m.id equals a.mac_idMenu
                        where a.mac_idUser == iduser && m.url == path
                        select new { sec = a.sec };
            if (lista.ToList().Count() > 0)
            {
                return true;
            }
            else
            {
                //return false;
                return true;
            }
        }
        public int? numSri()
        {
            //int num = 0;
            //int resultado = 0;
            //var sql = new sqlMetodos();
            //try
            //{
            //    num = (int)sql.EjecutarConsulta("select max(numSri) from comprasnumsri", null).Tables[0].Rows[0][0];
            //    num = num + 1;
            //}
            //catch
            //{
            //    num = 1;
            //}

            //resultado = sql.EjecutarComando("insert into comprasnumsri values (" + num + ")", null);
            //if (resultado == -1)
            //{
            //    numSri();
            //}

            //return num;
            int? num = 0;
            //string serie = (string)Session["serieCompras"];
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                try
                {
                    var listNum = db.COMPRASRETVALOR.Max(a => a.numSri);
                    num = listNum;
                    num = num + 1;

                }
                catch
                {

                }
            }
            return num;
        }
        public string grabarProveedor(string ruc, string razonSocial, string nomComercial, string estadoNatural, string estadoSociedad,
            string claseContribuyente, string obligadoCont, string actividadContribuyente, string clasificacionPyme, string direccion)
        {
            string grabar = "";
            try
            {
                using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
                {
                    Datos.PROVEEDORES p = new Datos.PROVEEDORES();
                    try
                    {
                        p = db.PROVEEDORES.Single(a => a.ruc == ruc);
                        return p.idProveedor.ToString();
                    }
                    catch
                    {
                        grabar = "S";
                    }
                    if (estadoNatural == "ACTIVO")
                    {
                        p.personaNatural = "N";
                    }
                    else
                    {
                        p.personaNatural = "J";
                    }
                    p.contribuyenteEspecial = "N";
                    if (claseContribuyente == "ESPECIAL")
                    {
                        p.contribuyenteEspecial = "S";
                    }
                    if (claseContribuyente == "RIMPE")
                    {
                        p.contribuyenteEspecial = "R";
                    }
                    if (obligadoCont == "Si")
                    {
                        p.obligado = "S";
                    }
                    else
                    {
                        p.obligado = "N";
                    }
                    p.clasificacionPyme = clasificacionPyme;
                    p.actividadContribuyente = actividadContribuyente;
                    p.direccion = direccion;
                    p.ruc = ruc;
                    p.nombre = razonSocial;
                    p.nombreComercial = nomComercial;
                    p.fechaActualizacion = DateTime.Today;
                    if (ruc.Length == 10)
                    {
                        p.tipoIdentificacion = "05";
                    }
                    else
                    {
                        if (ruc.Length == 13)
                        {
                            p.tipoIdentificacion = "04";
                        }
                        else
                        {
                            p.tipoIdentificacion = "06";
                        }
                    }
                    p.estado = "S";
                    if (grabar == "S")
                    {
                        db.PROVEEDORES.Add(p);
                    }
                    db.SaveChanges();
                    return p.idProveedor.ToString();
                }

            }
            catch
            {
                return "error";
            }
        }
        public string grabarCliente(string ruc, string razonSocial, string nomComercial, string estadoNatural, string estadoSociedad,
            string claseContribuyente, string obligadoCont, string actividadContribuyente, string clasificacionPyme, string direccion)
        {
            string grabar = "";
            try
            {
                using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
                {
                    Datos.CLIENTES p = new Datos.CLIENTES();
                    try
                    {
                        p = db.CLIENTES.Single(a => a.numeroIdentificacion == ruc);
                        return p.codCliente.ToString();
                    }
                    catch
                    {
                        grabar = "S";
                    }
                    if (estadoNatural == "ACTIVO")
                    {
                        p.personaNatural = "N";
                    }
                    else
                    {
                        p.personaNatural = "J";
                    }
                    p.contribuyenteEspecial = "N";
                    if (claseContribuyente == "ESPECIAL")
                    {
                        p.contribuyenteEspecial = "S";
                    }
                    if (claseContribuyente == "RIMPE")
                    {
                        p.contribuyenteEspecial = "R";
                    }
                    if (obligadoCont == "Si")
                    {
                        p.oblgConta = "S";
                    }
                    else
                    {
                        p.oblgConta = "N";
                    }
                    p.clasificacionPyme = clasificacionPyme;
                    p.actividadContribuyente = actividadContribuyente;
                    p.direccion = direccion;
                    p.numeroIdentificacion = ruc;
                    p.nombreRazonSocial = razonSocial;
                    p.representante = nomComercial;
                    p.fechaIngreso = DateTime.Today;
                    if (ruc.Length == 10)
                    {
                        p.tipoIdentificacion = "05";
                    }
                    else
                    {
                        if (ruc.Length == 13)
                        {
                            p.tipoIdentificacion = "04";
                        }
                        else
                        {
                            p.tipoIdentificacion = "06";
                        }
                    }
                    p.estado = "A";
                    if (grabar == "S")
                    {
                        db.CLIENTES.Add(p);
                    }
                    db.SaveChanges();
                    return p.codCliente.ToString();
                }

            }
            catch
            {
                return "error";
            }
        }
        public Boolean validaAbonosVentas(int idFactura)
        {

            string consulta = "";
            sqlMetodos sql = new sqlMetodos();
            DataTable dt;
            consulta = "select codFactura from abonos where codFactura = " + idFactura + "";
            dt = sql.EjecutarConsulta(consulta, null).Tables[0];
            if (dt.Rows.Count > 0)
            {
                return true;
            }

            return false;
        }
        public int CalcularEdad(DateTime birthDate, DateTime now)
        {
            int age = now.Year - birthDate.Year;
            if (now.Month < birthDate.Month || (now.Month == birthDate.Month && now.Day < birthDate.Day))
                age--;
            return age;
        }
        public string DevuelveMes(int numMes)
        {
            string mes = "";
            switch (numMes)
            {
                case 1:
                    mes = "ENERO";
                    break;
                case 2:
                    mes = "FEBRERO";
                    break;
                case 3:
                    mes = "MARZO";
                    break;
                case 4:
                    mes = "ABRIL";
                    break;
                case 5:
                    mes = "MAYO";
                    break;
                case 6:
                    mes = "JUNIO";
                    break;
                case 7:
                    mes = "JULIO";
                    break;
                case 8:
                    mes = "AGOSTO";
                    break;
                case 9:
                    mes = "SEPTIEMBRE";
                    break;
                case 10:
                    mes = "OCTUBBRE";
                    break;
                case 11:
                    mes = "NOVIEMBRE";
                    break;
                case 12:
                    mes = "DICIEMBRE";
                    break;
                case 13:
                    mes = "PRIMER SEMESTRE";
                    break;
                case 14:
                    mes = "SEGUNDO SEMESTRE";
                    break;
            }
            return mes;
        }
        public Boolean validaTipoRegimen(int regimen, int idMov, string anio, int idCli)
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {

                Boolean respuesta = true;
                DateTime fecInicial = Convert.ToDateTime(anio + "/01" + "/01 00:00:00");
                DateTime fecFinal = Convert.ToDateTime(anio + "/12" + "/31 23:59:59");
                if (regimen == 1 || regimen == 4)
                {
                    var contFac = db.GTINGRESOS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && (a.tipoFacturacion == 9 || a.tipoFacturacion == 8));
                    if (contFac.Count() > 0)
                    {
                        respuesta = false;
                    }
                    else
                    {
                        respuesta = true;
                    }
                }
                if (regimen == 2)
                {
                    var contFac = db.GTINGRESOS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && a.tipoFacturacion != 9);
                    if (contFac.Count() > 0)
                    {
                        respuesta = false;
                    }
                    else
                    {
                        respuesta = true;
                    }
                }
                if (regimen == 3)
                {
                    var contFac = db.GTINGRESOS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && a.tipoFacturacion != 8);
                    if (contFac.Count() > 0)
                    {
                        respuesta = false;
                    }
                    else
                    {
                        respuesta = true;
                    }
                }
                return respuesta;
            }
        }
        public string validaValorRegimen(int regimen, int idMov, string anio, int idCli)
        {
            try
            {
                using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
                {
                    string respuesta = "";
                    DateTime fecInicial = Convert.ToDateTime(anio + "/01" + "/01 00:00:00");
                    DateTime fecFinal = Convert.ToDateTime(anio + "/12" + "/31 23:59:59");
                    if (regimen == 2 || regimen == 3)
                    {
                        decimal valorIng = Convert.ToDecimal(db.GTINGRESOS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && a.tipoFacturacion == 9).Sum(b => b.@base));
                        decimal valorEgr = Convert.ToDecimal(db.GTNOTASCREDITO.Where(a => a.casilla == "411" && a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.idCliente == idCli && a.estado == true).Sum(b => b.valorIva));
                        decimal valor = valorIng - valorEgr;
                        if (valor == 0)
                        {
                            respuesta = "";
                        }
                        else
                        {
                            if (valor < 20000)
                            {
                                respuesta = "popular";
                            }
                            else
                            {
                                if (valor > 20000 && valor < 300000)
                                {
                                    respuesta = "emprendedor";
                                }
                                else
                                {
                                    respuesta = "general";
                                }
                            }
                        }
                    }

                    return respuesta;
                }
            }
            catch
            {
                return "";
            }

        }
        public void eliminarArchivos(string directorio)
        {
            try
            {
                foreach (string foundFile in System.IO.Directory.GetFiles(directorio))
                    System.IO.File.Delete(foundFile);
            }
            catch (Exception)
            {

            }

        }
        public void grabaProdStock(int idProducto, decimal precio,
          int idSucursal, int idBodega, int idUsuario, int max, int min,
          decimal costoEntrada, int cantidadEntrada, string tipo, string tipoMovimiento, int idEmpresa)
        {
            Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities();

            decimal costoTotalEntrada = costoEntrada * cantidadEntrada;
            decimal costoTotalActualProm = 0;
            decimal costoActualProm = 0;
            int cantidadActual = 0;


            if (tipo == "insert")
            {

                Datos.PRODSTOCK k = new Datos.PRODSTOCK();
                cantidadActual = cantidadEntrada;
                costoTotalActualProm = costoEntrada * cantidadEntrada;
                costoActualProm = costoEntrada;
                k.cantidad = cantidadEntrada;
                k.costoActual = costoEntrada;
                k.costoTotal = costoTotalEntrada;
                k.costoPromedio = costoEntrada;
                k.costoTotalPromedio = costoTotalEntrada;
                k.estado = "S";
                k.idBodega = idBodega;
                k.idSucursal = idSucursal;
                k.idUsuario = idUsuario;
                k.stockMaximo = max;
                k.stockMinimo = min;
                k.idProd = idProducto;
                k.idEmpresa = idEmpresa;
                db.PRODSTOCK.Add(k);
                db.SaveChanges();
            }
            else
            {

                Datos.PRODSTOCK k = new Datos.PRODSTOCK();
                k = db.PRODSTOCK.Single(a => a.idProd == idProducto && a.idSucursal == idSucursal && a.idBodega == idBodega);
                if (tipoMovimiento == "DEVENTRADA" || tipoMovimiento == "SALIDA")
                    cantidadEntrada = cantidadEntrada * -1;


                cantidadActual = Convert.ToInt32(devuelveTotalProd(idProducto, idSucursal, idBodega)) + cantidadEntrada;

                if (tipoMovimiento == "DEVENTRADA" || tipoMovimiento == "SALIDA")
                    cantidadEntrada = cantidadEntrada * -1;



                string tipoValoracion = devuelveTipoValoracion(idProducto);
                if (tipoValoracion == "PONDERADO")
                {
                    if (tipoMovimiento == "DEVENTRADA" || tipoMovimiento == "SALIDA")
                        costoTotalEntrada = costoTotalEntrada * -1;
                    if (costoTotalEntrada != 0)
                    {
                        costoTotalActualProm = Convert.ToDecimal(devuelveCostoKardex(idProducto, idSucursal, 1, idBodega)) + costoTotalEntrada;
                    }
                    else
                    {
                        costoTotalActualProm = Convert.ToDecimal(devuelveCostoPromedio(idProducto, idSucursal, 1, idBodega) * cantidadActual);
                    }
                    try
                    {
                        costoActualProm = costoTotalActualProm / cantidadActual;
                    }
                    catch
                    {
                        costoActualProm = 0;
                    }

                }
                if (tipoValoracion == "FIFO")
                {
                    costoTotalActualProm = costoEntrada * cantidadEntrada;
                    costoActualProm = costoEntrada;
                }
                k.cantidad = cantidadActual;
                k.costoActual = costoEntrada;
                k.costoTotal = costoEntrada * cantidadActual;
                k.costoPromedio = costoActualProm;
                k.costoTotalPromedio = costoTotalActualProm;
                k.estado = "S";
                k.idBodega = idBodega;
                k.idSucursal = idSucursal;
                k.idUsuario = idUsuario;
                if (max > 0)
                    k.stockMaximo = max;
                if (min > 0)
                    k.stockMinimo = min;
                k.idEmpresa = idEmpresa;
                db.SaveChanges();
            }
            DatosPonderados.cantidad = cantidadActual;
            DatosPonderados.costoPonderado = costoActualProm;
            DatosPonderados.totalPonderado = costoTotalActualProm;
        }
        public int Asignaciones(int idUser)
        {
            Clases.sqlMetodos sql = new Clases.sqlMetodos();
            string consulta = "SELECT count(asignacionusuario) from gtClientesServicios where estadoAprobado = 'APROBADO' AND estadoProceso <> 1 and asignacionUsuario = " + idUser;
            try
            {
                return v.validaNumInt(sql.EjecutarConsulta(consulta, null).Tables[0].Rows[0][0].ToString());
            }
            catch
            {
                return 0;
            }


        }
        public bool mensaje(int idServicio, string mensaje, int idRemitente, int idReceptor, string estado, string origen)
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                DateTime fecha = DateTime.Today;
                Datos.Mensajes p = new Datos.Mensajes();
                p.Mensaje = mensaje;
                p.FechaEnvio = fecha;
                p.RemitenteID = idRemitente;
                p.DestinatarioID = idReceptor;
                p.estado = estado;
                p.idServicio = idServicio;
                p.origen = origen;
                p.Leido = false;
                db.Mensajes.Add(p);
                db.SaveChanges();
                return true;
            }
        }
    }
}
