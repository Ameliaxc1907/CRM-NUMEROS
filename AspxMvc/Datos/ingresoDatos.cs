using System;

namespace AspxMvc.Datos
{
    public class ingresoDatos
    {
        DB_9AE444_facturacionAvEntities db = new DB_9AE444_facturacionAvEntities();

        public int GrabarCliente(string nombre, string tipoIdent, string numIdent, string direccion, string correo
            , string telfConv, string ext, string celular, string tipCli, string retenciones, string retFuente, string retIva
            , string numContribuyente, string oblgContabilidad, int idUser, int idEmpresa, int idSucursal
            , string NombreUsuario, string Password, string referido, string representante, DateTime fechaNac,
            string direccionOfi, string telefonoOfi, int idAseguradora, string esAseguradora,
            int idCiudad, int idVendedor, string codAuxiliar, int descuento, string observacion)
        {
            try
            {
                Datos.CLIENTES c = new Datos.CLIENTES();
                c.nombreRazonSocial = nombre;
                c.tipoIdentificacion = tipoIdent;
                c.numeroIdentificacion = numIdent;
                c.direccion = direccion;
                c.correo = correo;
                c.telefonoConvencional = telfConv;
                c.extension = ext;
                c.celular = celular;
                c.tipo_cliente = tipCli;
                c.retenciones = retenciones;
                c.retFuente = retFuente;
                c.retIva = retIva;
                c.idEmpresa = idEmpresa;
                c.idSucursal = idSucursal;
                c.estado = "A";
                c.NombreUsuario = NombreUsuario;
                c.Password = Password;
                c.oblgConta = oblgContabilidad;
                c.numContribuyente = numContribuyente;
                c.referencia = referido;
                c.representante = representante;
                c.fechaNacimiento = fechaNac;
                c.direccionOfi = direccionOfi;
                c.telefonoOfi = telefonoOfi;
                c.idAseguradora = idAseguradora;
                c.idVendedor = idVendedor;
                c.observaciones = observacion;
                c.fechaIngreso = DateTime.Today;
                db.CLIENTES.Add(c);
                db.SaveChanges();

                return c.codCliente;
            }
            catch
            {
                return -1;
            }

        }
    }
}