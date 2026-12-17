using System;
using System.Linq;
using AspxMvc.GestionTributaria;

namespace AspxMvc
{
    public partial class GTVENTAS
    {
        private void ConfigurarDesgloseServicio(int idClienteServicio = 0)
        {
            if (ucServicioDesglose == null)
                return;

            int idServicio = v.validaNumInt(ddlServicios.SelectedValue);
            if (!ServicioDesgloseService.EsServicioAplicable(idServicio))
            {
                ucServicioDesglose.Ocultar();
                return;
            }

            int idCli = txtNombreC.Entries.Count > 0 ? v.validaNumInt(txtNombreC.Entries[0].Value) : v.validaNumInt(lblIdCliente.Text);
            string clienteNombre = txtNombreC.Entries.Count > 0 ? txtNombreC.Entries[0].Text : string.Empty;
            string clienteIdentificacion = string.Empty;
            if (idCli > 0)
            {
                var cli = db.CLIENTES.AsNoTracking().SingleOrDefault(c => c.codCliente == idCli);
                if (cli != null)
                {
                    if (string.IsNullOrWhiteSpace(clienteNombre))
                        clienteNombre = cli.nombreRazonSocial;
                    clienteIdentificacion = cli.numeroIdentificacion ?? string.Empty;
                }
            }

            string servNombre = ddlServicios.SelectedItem != null ? ddlServicios.SelectedItem.Text.Trim() : string.Empty;
            string lineaNombre = ddlServicioLinea.SelectedItem != null ? ddlServicioLinea.SelectedItem.Text.Trim() : string.Empty;
            string tipoRegistro = EsModoCotizacion() ? "COTIZACION" : "VENTA";
            string numDoc = EsModoCotizacion() ? (txtCotizacion != null ? txtCotizacion.Text.Trim() : string.Empty) : lblIdVenta.Text;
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
                descuentoPorcentaje: ObtenerDescuentoPorcentaje(),
                cargoExtra: v.validaNum(txtExtra.Text),
                porcentajeIva: PorcentajeIvaCotizacionActual(),
                recargoLegalPorcentaje: ObtenerPorcentajeRecargoLegal(),
                precioInputClientId: txtValorSolicitar != null ? txtValorSolicitar.ClientID : string.Empty);
        }

        private void OcultarDesgloseServicio()
        {
            if (ucServicioDesglose != null)
                ucServicioDesglose.Ocultar();
        }

        private decimal ObtenerTotalAdicionalesDesglose()
        {
            if (ucServicioDesglose == null || !ucServicioDesglose.EstaActivo)
                return 0m;
            int idServicio = v.validaNumInt(ddlServicios.SelectedValue);
            return ucServicioDesglose.ObtenerTotalAdicionalesCobrables(idServicio, v.validaNum(txtValorSolicitar.Text));
        }
    }
}
