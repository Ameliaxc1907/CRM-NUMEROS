using System;
using System.Linq;

namespace AspxMvc.Clases
{
    public class AsientoObj
    {
        public string GrabaAsientoTransaccional(int idMovimiento, DateTime fecha, string cuenta, string concepto, string ruc, string tipo, string origen, string observacion, Datos.DB_9AE444_facturacionAvEntities db, decimal valorDebe, decimal valorHaber, int idCli, int tipoRelacion, int num, decimal baseRet, int idRet, int idEmpresa, int idTrs,int idClasificacion, string formaPago)
        {
            try
            {
                var c = new Datos.CONTASIENTOS();
                c.fecha = fecha;
                c.cuenta = cuenta;
                c.debe = valorDebe;
                c.haber = valorHaber;
                c.cerrado = false;
                c.descripcion = concepto;
                c.estado = true;
                c.idCLi = idCli;
                try
                {
                    c.movimientoTexto = db.CONTPLANCUENTAS.Single(a => a.codigo == cuenta).cuenta;
                }
                catch
                {
                    c.movimientoTexto = "";
                }

                c.numAsiento = num.ToString();
                c.idMovimiento = idMovimiento;
                c.asientoInicial = false;
                c.origen = origen;
                c.tipo = tipo;
                c.ruc = ruc;
                c.observacion = observacion;
                c.@base = baseRet;
                c.idRet = idRet;
                c.idEmpresa = idEmpresa;
                c.idTrs = idTrs;
                c.fechaRegistro = DateTime.Now;
                c.idClasificacion = idClasificacion;
                c.formaPago = formaPago;
                c.tipoRelacion = tipoRelacion;
                db.CONTASIENTOS.Add(c);
                return "ok";
            }
            catch
            {
                return "error";
            }
        }
        public int numAsiento()
        {
            int num = 0;
            int resultado = 0;
            var sql = new sqlMetodos();
            try
            {
                num = (int)sql.EjecutarConsulta("select max(numasiento) from contnumasiento", null).Tables[0].Rows[0][0];
                num = num + 1;
            }
            catch
            {
                num = 1;
            }

            resultado = sql.EjecutarComando("insert into contnumasiento values (" + num + ")", null);
            if (resultado == -1)
            {
                numAsiento();
            }

            return num;
        }
        public string ReversoAsiento(int idMovimiento, DateTime fecha, string cuenta, string concepto, string ruc, string tipo, string origen, decimal valorDebe, decimal valorHaber)
        {
            try
            {
                using (var db = new Datos.DB_9AE444_facturacionAvEntities())
                {
                    var c = new Datos.CONTASIENTOS();
                    c.fecha = fecha;
                    c.cuenta = cuenta;
                    c.debe = valorHaber;
                    c.haber = valorDebe;
                    c.cerrado = false;
                    c.descripcion = concepto;
                    c.estado = true;
                    c.idCLi = db.PROVEEDORES.Single(a => a.ruc == ruc).idProveedor;
                    c.movimientoTexto = db.CONTPLANCUENTAS.Single(a => a.codigo == cuenta).cuenta;
                    c.idMovimiento = idMovimiento;
                    c.asientoInicial = false;
                    db.CONTASIENTOS.Add(c);
                    db.SaveChanges();
                }

                return "ok";
            }
            catch
            {
                return "error";
            }
        }
        public string GrabaAsiento(int idMovimiento, string movimientoTexto, DateTime fecha, string cuenta, string concepto, string ruc, string tipo, string origen, string observacion, decimal valorDebe, decimal valorHaber, int idCli, int num, decimal baseRet, int idRet, int idEmpresa, int sec, int idUser, string asiento, int idTrs)
        {
            try
            {
                using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
                {
                    var c = new Datos.CONTASIENTOS();
                    if (sec != 0)
                    {
                        c = db.CONTASIENTOS.Single(a => a.sec == sec);
                    }
                    c.movimientoTexto = movimientoTexto;
                    c.fecha = fecha;
                    c.cuenta = cuenta;
                    c.debe = valorDebe;
                    c.haber = valorHaber;
                    c.descripcion = concepto;
                    if (sec == 0)
                    {
                        c.idCLi = idCli;
                        c.numAsiento = num.ToString();
                        c.idMovimiento = idMovimiento;
                        if (asiento == "S")
                            c.asientoInicial = true;
                        else
                            c.asientoInicial = false;
                        if (origen == "")
                        {
                            c.origen = "AJUSTE";
                        }
                        else
                        {
                            c.origen = origen;
                        }
                        if (tipo == "")
                        {
                            c.tipo = tipo;
                        }
                        else
                        {
                            c.tipo = "ASIENTO";
                        }
                        c.ruc = ruc;
                        c.estado = true;
                        c.cerrado = false;
                        c.observacion = observacion;
                        c.@base = baseRet;
                        c.idRet = idRet;
                        c.idEmpresa = idEmpresa;
                        c.idUser = idUser;
                        c.fechaRegistro = DateTime.Now;
                        c.idTrs = idTrs;
                        db.CONTASIENTOS.Add(c);
                    }
                    db.SaveChanges();
                    return "ok";
                }
            }
            catch
            {
                return "error";
            }
        }
        public string GrabaAsientoRev(int idMovimiento, string movimientoTexto, DateTime fecha, string cuenta, string concepto, string ruc, string tipo, string origen, string observacion, decimal valorDebe, decimal valorHaber, int idCli, int num, decimal baseRet, int idRet, int idEmpresa, int sec, int idUser, bool asiento, int idTrs)
        {
            try
            {
                using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
                {
                    var c = new Datos.CONTASIENTOS();
                    c.idMovimiento = idMovimiento;
                    c.movimientoTexto = movimientoTexto;
                    c.fecha = fecha;
                    c.cuenta = cuenta;
                    c.debe = valorDebe;
                    c.haber = valorHaber;
                    c.descripcion = concepto;
                    c.idCLi = idCli;
                    c.numAsiento = num.ToString();
                    c.asientoInicial = asiento;
                    c.origen = origen;
                    c.tipo = tipo;
                    c.ruc = ruc;
                    c.estado = false;
                    c.cerrado = false;
                    c.observacion = observacion;
                    c.@base = baseRet;
                    c.idRet = idRet;
                    c.idEmpresa = idEmpresa;
                    c.idUser = idUser;
                    c.fechaRegistro = DateTime.Now;
                    c.idTrs = idTrs;
                    db.CONTASIENTOS.Add(c);

                    db.SaveChanges();
                    return "ok";
                }
            }
            catch
            {
                return "error";
            }
        }
    }
}