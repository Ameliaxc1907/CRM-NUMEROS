using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Entity;
using System.Data.Entity.Core.Objects;
using System.Data.SqlClient;
using System.Globalization;
using System.Linq;
using System.Reflection;

namespace AspxMvc
{
    internal static partial class Cliente360ActividadService
    {
        internal sealed class CambioCliente
        {
            internal object Entidad;
            internal string Tipo;
            internal EntityState Estado;
            internal int Usuario;
            internal int Cliente;
            internal int ClienteAnterior;
            internal string Accion;
        }

        private static readonly Dictionary<string, string> Etiquetas = new Dictionary<string, string>
        {
            { "CLIENTES", "cliente" }, { "CLIENTEPASSWORD", "credenciales del cliente" },
            { "GTCLIENTESSERVICIOS", "venta o cotización" }, { "GTCLIENTEPERIODSERV", "servicio periódico" },
            { "GTCONTACTOS", "contacto del cliente" }, { "GTEMAILPARAM", "correo de contacto" },
            { "GTTELEFONOSPARAM", "teléfono de contacto" }, { "GTACTIVIDADRELACION", "actividad económica" },
            { "GTORDENES", "orden de servicio" }, { "GTPAGOS", "pago del cliente" },
            { "GTPAGOSERVICIOS", "pago del servicio" }, { "GTFLUJOESTADO", "movimiento de servicio" },
            { "GTSERVICIODEVREQ", "requisito del servicio" }, { "GTCOMPRAS", "compra" },
            { "GTCOMPRASDETALLE", "detalle de compra" }, { "GTINGRESOS", "ingreso" },
            { "GTINGRESODETALLE", "detalle de ingreso" }, { "GTDECLARACIONIVA", "declaración de IVA" },
            { "GTNOTASCREDITO", "nota de crédito de ingresos" }, { "GTNOTASCREDITODETALLES", "detalle de nota de crédito" },
            { "GTNOTASCREDITOCOMPRAS", "nota de crédito de compras" },
            { "GTNOTASCREDITOCOMPRASDETALLES", "detalle de nota de crédito de compras" },
            { "GTINICIAL", "datos iniciales de renta" }, { "GTINICIALANIOSANTERIORES", "renta de años anteriores" },
            { "GTGASTOSBIENES", "bienes del cliente" }, { "GTGASTOSDEPRECIACION", "depreciación" },
            { "GTGASTOSEMP", "gastos de la actividad" }, { "GTGASTOSPERSONALES", "gastos personales" },
            { "GTGASTOSREBAJAS", "rebajas de gastos personales" }, { "GTGASTOSRENTAS", "gastos de renta" },
            { "GTINGRESOINFORMATIVO", "ingresos informativos" }, { "GTINGRESORETE", "retenciones de ingresos" },
            { "GTINGRESOSOTROS", "otros ingresos" }, { "GTINGRESOSRELDEP", "ingresos en relación de dependencia" },
            { "GTRENTASEXENTAS", "rentas exentas" },
            { "GTANALISISTRAMITES", "gestión de trámite" }, { "FACTURA", "factura del cliente" },
            { "PEDIDOS", "pedido del cliente" }, { "NOTASCREDITO", "nota de crédito del cliente" },
            { "NOTASDEBITO", "nota de débito del cliente" }
        };

        internal static List<CambioCliente> CapturarCambios(Datos.DB_9AE444_facturacionAvEntities db)
        {
            var cambios = new List<CambioCliente>();
            int usuario = UsuarioActual();
            foreach (var entry in db.ChangeTracker.Entries().Where(e => e.State == EntityState.Added
                || e.State == EntityState.Modified || e.State == EntityState.Deleted))
            {
                string tipo = ObjectContext.GetObjectType(entry.Entity.GetType()).Name;
                var propiedad = PropiedadCliente(entry.Entity);
                if (!Etiquetas.ContainsKey(tipo) && propiedad == null) continue;
                if (entry.State == EntityState.Modified && !entry.CurrentValues.PropertyNames.Any(p =>
                    entry.Property(p).IsModified && !Equals(entry.OriginalValues[p], entry.CurrentValues[p]))) continue;
                int anterior = 0;
                if (propiedad != null && entry.State != EntityState.Added)
                    anterior = Entero(entry.OriginalValues[propiedad.Name]);
                var cambio = new CambioCliente
                {
                    Entidad = entry.Entity, Tipo = tipo, Estado = entry.State, Usuario = usuario,
                    Cliente = propiedad == null ? 0 : Entero(propiedad.GetValue(entry.Entity, null)),
                    ClienteAnterior = anterior,
                    Accion = (entry.State == EntityState.Added ? "Registro de " : entry.State == EntityState.Deleted
                        ? "Eliminación de " : "Actualización de ") + (Etiquetas.ContainsKey(tipo) ? Etiquetas[tipo] : "información del cliente")
                };
                cambios.Add(cambio);
                var venta = entry.Entity as Datos.GTCLIENTESSERVICIOS;
                if (venta != null)
                {
                    bool cotizacion = string.Equals((venta.estado ?? string.Empty).Trim(), "COTIZACION", StringComparison.OrdinalIgnoreCase);
                    cambio.Accion = (cotizacion ? "Cotización " : "Venta ") + (entry.State == EntityState.Added ? "creada"
                        : entry.State == EntityState.Deleted || string.Equals(venta.estadoEliminado, "SI", StringComparison.OrdinalIgnoreCase) ? "eliminada" : "actualizada");
                }
            }
            try { ResolverClientes(db, cambios); }
            catch (Exception ex) { System.Diagnostics.Trace.TraceWarning("Cliente 360: no se pudo resolver la relación del cliente ({0}).", ex.GetType().Name); }
            return cambios;
        }

        internal static void RegistrarCambios(Datos.DB_9AE444_facturacionAvEntities db, List<CambioCliente> cambios)
        {
            if (cambios.Count == 0) return;
            try
            {
                foreach (var cambio in cambios.Where(c => c.Estado != EntityState.Deleted))
                {
                    var propiedad = PropiedadCliente(cambio.Entidad);
                    if (propiedad != null) cambio.Cliente = Entero(propiedad.GetValue(cambio.Entidad, null));
                }
                ResolverClientes(db, cambios.Where(c => c.Cliente <= 0).ToList());
                var actividades = new List<ActividadCliente>();
                foreach (var cambio in cambios)
                {
                    int id = Identificador(cambio.Entidad);
                    string referencia = id > 0 ? "Registro #" + id.ToString(CultureInfo.InvariantCulture) + "." : "Información vinculada al cliente.";
                    foreach (int cliente in new[] { cambio.Cliente, cambio.ClienteAnterior }.Where(c => c > 0).Distinct())
                        actividades.Add(new ActividadCliente { Cliente = cliente, Usuario = cambio.Usuario, Accion = cambio.Accion, Detalle = referencia });
                }
                RegistrarLote(db, actividades);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceWarning("Cliente 360: no se pudo registrar el cambio de datos ({0}).", ex.GetType().Name);
            }
        }

        private static PropertyInfo PropiedadCliente(object entidad)
        {
            string tipo = ObjectContext.GetObjectType(entidad.GetType()).Name;
            return entidad.GetType().GetProperties().FirstOrDefault(p =>
                (p.Name.Equals("idCliente", StringComparison.OrdinalIgnoreCase) || p.Name == "codCliente"
                    || ((tipo == "GTINICIAL" || tipo == "GTINICIALANIOSANTERIORES") && p.Name == "idCli")
                    || ((tipo == "FACTURA" || tipo == "PEDIDOS" || tipo == "NOTASCREDITO" || tipo == "NOTASDEBITO") && p.Name == "codClientes"))
                && (p.PropertyType == typeof(int) || p.PropertyType == typeof(int?)));
        }

        private static int Entero(object valor)
        {
            return valor == null || valor == DBNull.Value ? 0 : Convert.ToInt32(valor, CultureInfo.InvariantCulture);
        }

        private static int Identificador(object entidad)
        {
            var propiedad = entidad.GetType().GetProperties().FirstOrDefault(p => p.Name == "sec" || p.Name == "codCliente" || p.Name == "Id" || p.Name == "codFactura");
            return propiedad == null ? 0 : Entero(propiedad.GetValue(entidad, null));
        }

        private static void ResolverClientes(Datos.DB_9AE444_facturacionAvEntities db, List<CambioCliente> cambios)
        {
            var relaciones = new Dictionary<string, string[]>
            {
                { "GTFLUJOESTADO", new[] { "idServicioFlujo", "GTCLIENTESSERVICIOS" } },
                { "GTANALISISTRAMITES", new[] { "idVenta", "GTCLIENTESSERVICIOS" } },
                { "GTSERVICIODEVREQ", new[] { "idClientesServicios", "GTCLIENTESSERVICIOS" } },
                { "GTINICIAL", new[] { "idServicio", "GTCLIENTESSERVICIOS" } },
                { "GTINICIALANIOSANTERIORES", new[] { "idServicio", "GTCLIENTESSERVICIOS" } },
                { "GTCOMPRASDETALLE", new[] { "idFactura", "GTCOMPRAS" } },
                { "GTINGRESODETALLE", new[] { "idFactura", "GTINGRESOS" } },
                { "GTNOTASCREDITODETALLES", new[] { "idNC", "GTNOTASCREDITO" } },
                { "GTNOTASCREDITOCOMPRASDETALLES", new[] { "idNC", "GTNOTASCREDITOCOMPRAS" } }
            };
            foreach (var grupo in cambios.Where(c => c.Cliente <= 0 && relaciones.ContainsKey(c.Tipo)).GroupBy(c => relaciones[c.Tipo][1]))
            {
                var pendientes = grupo.Select(c => new
                {
                    Cambio = c,
                    Id = Entero(c.Entidad.GetType().GetProperty(relaciones[c.Tipo][0]).GetValue(c.Entidad, null))
                }).Where(c => c.Id > 0).ToList();
                var ids = pendientes.Select(c => c.Id).Distinct().ToList();
                for (int inicio = 0; inicio < ids.Count; inicio += 500)
                {
                    var lote = ids.Skip(inicio).Take(500).ToArray();
                    var parametros = lote.Select((id, i) => new SqlParameter("@id" + i, id)).ToArray();
                    var clientes = db.Database.SqlQuery<RelacionCliente>("SELECT sec AS Id, ISNULL(idCliente,0) AS Cliente FROM dbo."
                        + grupo.Key + " WHERE sec IN (" + string.Join(",", parametros.Select(p => p.ParameterName)) + ")", parametros)
                        .ToDictionary(c => c.Id, c => c.Cliente);
                    foreach (var pendiente in pendientes.Where(p => clientes.ContainsKey(p.Id))) pendiente.Cambio.Cliente = clientes[pendiente.Id];
                }
            }
        }

        private sealed class RelacionCliente
        {
            public int Id { get; set; }
            public int Cliente { get; set; }
        }

        internal static void Registrar(Datos.DB_9AE444_facturacionAvEntities db, int clienteId, int usuarioId, string accion, string detalle)
        {
            if (clienteId <= 0 || string.IsNullOrWhiteSpace(accion)) return;
            RegistrarLote(db, new List<ActividadCliente> { new ActividadCliente { Cliente = clienteId, Usuario = usuarioId, Accion = accion, Detalle = detalle } });
        }

        private sealed class ActividadCliente
        {
            internal int Cliente, Usuario;
            internal string Accion, Detalle;
        }

        private static void RegistrarLote(Datos.DB_9AE444_facturacionAvEntities db, List<ActividadCliente> actividades)
        {
            try
            {
                for (int inicio = 0; inicio < actividades.Count; inicio += 200)
                {
                    var parametros = new List<SqlParameter>();
                    var filas = new List<string>();
                    int i = 0;
                    foreach (var actividad in actividades.Skip(inicio).Take(200))
                    {
                        string comentario = ("Acción automática: " + actividad.Accion.Trim() + ". " + (actividad.Detalle ?? string.Empty).Trim()).Trim();
                        parametros.Add(new SqlParameter("@cliente" + i, actividad.Cliente));
                        parametros.Add(new SqlParameter("@usuario" + i, Math.Max(0, actividad.Usuario)));
                        parametros.Add(new SqlParameter("@comentario" + i, SqlDbType.NVarChar, 2000) { Value = comentario.Length > 2000 ? comentario.Substring(0, 2000) : comentario });
                        filas.Add("(@cliente" + i + ",@usuario" + i + ",GETDATE(),N'Actividad automática','RESUELTO',@comentario" + i + ")");
                        i++;
                    }
                    db.Database.ExecuteSqlCommand(@"IF OBJECT_ID('dbo.Xperticia360Atencion','U') IS NOT NULL
                        INSERT dbo.Xperticia360Atencion(ClienteId,UsuarioId,FechaAtencion,TipoAtencion,Estado,Comentario) VALUES "
                        + string.Join(",", filas), parametros.ToArray());
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceWarning("Cliente 360: no se pudo registrar la actividad transaccional ({0}).", ex.GetType().Name);
            }
        }

        internal static void RegistrarVenta(Datos.DB_9AE444_facturacionAvEntities db, int ventaId, int usuarioId, string accion)
        {
            try
            {
                int cliente = db.GTCLIENTESSERVICIOS.Where(v => v.sec == ventaId).Select(v => v.idCliente ?? 0).FirstOrDefault();
                Registrar(db, cliente, usuarioId, accion, "Orden #" + ventaId.ToString(CultureInfo.InvariantCulture) + ".");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceWarning("Cliente 360: no se pudo vincular la orden ({0}).", ex.GetType().Name);
            }
        }
    }
}
