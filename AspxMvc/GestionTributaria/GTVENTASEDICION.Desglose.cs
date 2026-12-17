using System;
using System.Linq;

namespace AspxMvc.GestionTributaria
{
    public partial class GTVENTASEDICION
    {
        private void ConfigurarDesgloseServicioEdicion(int idClienteServicio = 0)
        {
            if (ucServicioDesglose == null)
                return;

            int idServicio = v.validaNumInt(ddlServicios.SelectedValue);
            if (!ServicioDesgloseService.EsServicioAplicable(idServicio))
            {
                ucServicioDesglose.Ocultar();
                return;
            }

            if (idClienteServicio <= 0)
                idClienteServicio = v.validaNumInt(lblIdVenta.Text);

            int idCli = txtNombreC.Entries.Count > 0 ? v.validaNumInt(txtNombreC.Entries[0].Value) : v.validaNumInt(lblIdCliente.Text);
            string clienteNombre = txtNombreC.Entries.Count > 0 ? txtNombreC.Entries[0].Text : string.Empty;
            string clienteIdentificacion = string.Empty;
            if (idCli > 0)
            {
                using (var ctx = new Datos.DB_9AE444_facturacionAvEntities())
                {
                    var cli = ctx.CLIENTES.AsNoTracking().SingleOrDefault(c => c.codCliente == idCli);
                    if (cli != null)
                    {
                        if (string.IsNullOrWhiteSpace(clienteNombre))
                            clienteNombre = cli.nombreRazonSocial;
                        clienteIdentificacion = cli.numeroIdentificacion ?? string.Empty;
                    }
                }
            }

            string servNombre = ddlServicios.SelectedItem != null ? ddlServicios.SelectedItem.Text.Trim() : string.Empty;
            string lineaNombre = ddlServicioLinea.SelectedItem != null ? ddlServicioLinea.SelectedItem.Text.Trim() : string.Empty;
            bool esCotizacion = !string.IsNullOrWhiteSpace(txtCotizacion.Text) && string.IsNullOrWhiteSpace(lblNumProceso.Text);
            string tipoRegistro = esCotizacion ? "COTIZACION" : "VENTA";
            string numDoc = esCotizacion ? txtCotizacion.Text.Trim() : lblNumProceso.Text.Trim();
            if (string.IsNullOrWhiteSpace(numDoc) && idClienteServicio > 0)
                numDoc = idClienteServicio.ToString();

            ucServicioDesglose.Configurar(
                idServicio: idServicio,
                servicioNombre: servNombre,
                lineaServicio: lineaNombre,
                idClienteServicio: idClienteServicio,
                idCliente: idCli,
                clienteNombre: clienteNombre,
                clienteIdentificacion: clienteIdentificacion,
                tipoRegistro: tipoRegistro,
                numeroDocumento: numDoc,
                precioPrincipal: v.validaNum(txtValorSolicitar.Text),
                descuentoPorcentaje: ObtenerDescuentoPorcentajeEdicion(),
                cargoExtra: v.validaNum(txtExtra.Text),
                porcentajeIva: v.validaNum(ddlIva.SelectedValue),
                recargoLegalPorcentaje: 0m,
                precioInputClientId: txtValorSolicitar != null ? txtValorSolicitar.ClientID : string.Empty);
        }

        private void OcultarDesgloseServicioEdicion()
        {
            if (ucServicioDesglose != null)
                ucServicioDesglose.Ocultar();
        }

        private decimal ObtenerTotalAdicionalesDesgloseEdicion()
        {
            if (ucServicioDesglose == null || !ucServicioDesglose.EstaActivo)
                return 0m;
            int idServicio = v.validaNumInt(ddlServicios.SelectedValue);
            return ucServicioDesglose.ObtenerTotalAdicionalesCobrables(idServicio, v.validaNum(txtValorSolicitar.Text));
        }

        private void GuardarDesgloseServicioEdicion(int idClienteServicio, int idServicio, bool esCotizacion = false)
        {
            if (ucServicioDesglose == null || !ucServicioDesglose.EstaActivo)
                return;
            var desglose = ucServicioDesglose.ObtenerDesgloseValidado(idServicio);
            int usuarioId = v.validaNumInt(Convert.ToString(Session["userId"]));
            ServicioDesgloseService.Guardar(idClienteServicio, idServicio, desglose, usuarioId);
            if (!esCotizacion)
            {
                try
                {
                    ServicioDesgloseService.GenerarYGuardarFichaInternaAutomatica(
                        idClienteServicio, usuarioId, Server.MapPath("~/imagenes/numeros-logo.png"));
                }
                catch (Exception exFicha)
                {
                    System.Diagnostics.Trace.TraceError("Error al generar ficha interna automática en GTVENTASEDICION #{0}: {1}", idClienteServicio, exFicha);
                }
            }
        }
    }
}
