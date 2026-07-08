using System;

namespace AspxMvc.Clases
{
    public class Administracion
    {
        public string devuelvePass(string pass)
        {
            Encriptar en = new Encriptar();
            pass = en.EncriptarCadenaDeCaracteres(pass, "perishairport");
            return pass;
        }
        public int cargaUsuario(string nombre, string usuario, string pass, string estado, int idUser, int idEmpresa, int idSucursal, int idCaja)
        {
            //validaciones o calculos en el servidor para usuario
            AdminUsuario cd = new AdminUsuario();
            string desencriptado;
            Encriptar en = new Encriptar();
            pass = en.EncriptarCadenaDeCaracteres(pass, "perishairport");
            desencriptado = en.DesencriptarCadenaDeCaracteres(pass, "perishairport");
            return cd.grabaUsuario(nombre, usuario, pass, estado, idUser, idEmpresa, idSucursal, idCaja);
        }
        public int datosLogin(string usuario, string pass)
        {
            try
            {
                AdminUsuario cd = new AdminUsuario();
                Encriptar en = new Encriptar();
                string passSinEncriptar = pass;
                pass = en.EncriptarCadenaDeCaracteres(pass, "perishairport");
                return cd.loginUser(usuario, pass);
            }
            catch (Exception)
            {
                return 0;
                throw;
            }
        }
    }
}