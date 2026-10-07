using System;
using System.Linq;

namespace AspxMvc.Clases
{
    public class AdminUsuario
    {
        Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities();
        public int grabaUsuario(string nombre, string usuario, string pass, string estado, int idUser, int idEmpresa, int idSucursal, int idCaja)
        {
            try
            {
                Datos.Usuario us = new Datos.Usuario();
                us.usu_estado = estado;
                us.usu_nombre = nombre;
                us.usu_usuPassword = pass;
                us.usu_userName = usuario;
                us.usuario1 = idUser;
                us.idEmpresa = idEmpresa;
                us.idSucursal = idSucursal;
                us.idCaja = idCaja;
                db.Usuario.Add(us);
                using (var transaccion = db.Database.BeginTransaction())
                {
                    db.SaveChanges();
                    CambioPasswordService.MarcarPendiente(db, us.usu_secuencial);
                    transaccion.Commit();
                }
                return us.usu_secuencial;
            }
            catch
            {

                return 0;


            }
        }
        public int verificaUser(string userName)
        {
            try
            {
                Datos.Usuario us = new Datos.Usuario();
                us = db.Usuario.Single(a => a.usu_userName == userName);
                return 1;
            }
            catch
            {
                return 0;

            }
        }
        public int loginUser(string userName, string pass)
        {
            try
            {
                Datos.Usuario us = new Datos.Usuario();
                us = db.Usuario.Single(a => a.usu_userName == userName && a.usu_usuPassword == pass && a.usu_estado == "A");
                return us.usu_secuencial;
            }
            catch(Exception ex)
            {
                string err = ex.Message;
                return 0;

            }

        }

    }
}
