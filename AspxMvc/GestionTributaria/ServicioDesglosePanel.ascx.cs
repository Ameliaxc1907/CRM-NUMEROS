using System;
using System.Web.Script.Serialization;
using System.Web.UI;

namespace AspxMvc.GestionTributaria
{
    public partial class ServicioDesglosePanel : UserControl
    {
        public bool EstaActivo
        {
            get { return pnlContenedor != null && pnlContenedor.Visible; }
        }

        public void Configurar(
            int idServicio,
            string servicioNombre,
            string lineaServicio,
            int idClienteServicio,
            int idCliente,
            string clienteNombre,
            string clienteIdentificacion,
            string tipoRegistro,
            string numeroDocumento,
            decimal precioPrincipal,
            decimal descuentoPorcentaje,
            decimal cargoExtra,
            decimal porcentajeIva,
            decimal recargoLegalPorcentaje,
            string precioInputClientId,
            ServicioDesgloseCabeceraDto desgloseExistente = null)
        {
            bool aplicable = ServicioDesgloseService.EsServicioAplicable(idServicio);
            pnlContenedor.Visible = aplicable;
            if (!aplicable)
            {
                hfDesgloseJson.Value = string.Empty;
                hfContextoJson.Value = string.Empty;
                return;
            }

            ServicioDesgloseCabeceraDto dto = desgloseExistente
                ?? (idClienteServicio > 0 ? ServicioDesgloseService.CargarPorClienteServicio(idClienteServicio) : null);

            bool esDesdeHf = false;
            if (dto == null)
            {
                esDesdeHf = !string.IsNullOrWhiteSpace(hfDesgloseJson.Value);
                dto = ServicioDesgloseService.DeserializarYRecalcular(hfDesgloseJson.Value, idServicio, precioPrincipal);
            }

            if (dto.IdServicio != idServicio)
            {
                dto = new ServicioDesgloseCabeceraDto
                {
                    IdServicio = idServicio,
                    PrecioPrincipal = precioPrincipal,
                    NombreServicio = servicioNombre,
                    LineaServicio = lineaServicio
                };
            }
            else
            {
                dto.NombreServicio = servicioNombre;
                dto.LineaServicio = lineaServicio;
                if (esDesdeHf && precioPrincipal > 0m && Math.Abs(precioPrincipal - dto.TotalServicio) > 0.009m)
                {
                    dto.PrecioPrincipal = Math.Max(0m, precioPrincipal - dto.TotalServiciosAsociados - dto.TotalAdicionalesCobrables);
                }
                else if (!esDesdeHf && dto.IdCabecera == 0)
                {
                    dto.PrecioPrincipal = Math.Max(0m, precioPrincipal - dto.TotalServiciosAsociados - dto.TotalAdicionalesCobrables);
                }
            }

            ServicioDesgloseService.Recalcular(dto);
            hfDesgloseJson.Value = ServicioDesgloseService.Serializar(dto);

            bool esAsesoriaAsociados = ServicioDesgloseService.EsServicioConServiciosAsociados(idServicio);
            bool usaBuscadorCatalogo = idServicio == ServicioDesgloseService.IdAsesoriaTributaria
                || idServicio == ServicioDesgloseService.IdAsesoriaMunicipal
                || idServicio == ServicioDesgloseService.IdAsesoriaLaboral;
            var serviciosDisponibles = esAsesoriaAsociados
                ? ServicioDesgloseService.ObtenerServiciosAsociadosDisponibles(idServicio, idCliente)
                : new System.Collections.Generic.List<ServicioAsociadoCatalogoDto>();

            hfContextoJson.Value = new JavaScriptSerializer { MaxJsonLength = 2097152 }.Serialize(new
            {
                idClienteServicio = idClienteServicio,
                idCliente = idCliente,
                clienteNombre = clienteNombre ?? string.Empty,
                clienteIdentificacion = clienteIdentificacion ?? string.Empty,
                idServicio = idServicio,
                servicioNombre = servicioNombre ?? string.Empty,
                lineaServicio = lineaServicio ?? string.Empty,
                tipoRegistro = tipoRegistro ?? "COTIZACION",
                numeroDocumento = numeroDocumento ?? string.Empty,
                descuentoPorcentaje = descuentoPorcentaje,
                cargoExtra = cargoExtra,
                porcentajeIva = porcentajeIva,
                recargoLegalPorcentaje = recargoLegalPorcentaje,
                precioInputId = precioInputClientId ?? string.Empty,
                esAsesoriaAsociados = esAsesoriaAsociados,
                usaBuscadorCatalogo = usaBuscadorCatalogo,
                serviciosDisponibles = serviciosDisponibles,
                pdfHandlerUrl = ResolveUrl("~/GestionTributaria/ServicioDesglosePdf.ashx")
            });

            string initScript = string.Format(
                "if(window.dsgInitPanel){{window.dsgInitPanel('{0}','{1}','{2}');}}",
                ClientID, hfDesgloseJson.ClientID, hfContextoJson.ClientID);
            ScriptManager.RegisterStartupScript(this, typeof(ServicioDesglosePanel), "dsgInit_" + ClientID, initScript, true);
        }

        public void Ocultar()
        {
            pnlContenedor.Visible = false;
            hfDesgloseJson.Value = string.Empty;
            hfContextoJson.Value = string.Empty;
            ScriptManager.RegisterStartupScript(
                this,
                typeof(ServicioDesglosePanel),
                "dsgHide_" + ClientID,
                "var el=document.querySelector('.dsg-precio-composicion');if(el){el.style.display='none';el.textContent='';}",
                true);
        }

        public ServicioDesgloseCabeceraDto ObtenerDesgloseValidado(int idServicio, decimal precioPrincipalFallback = 0m)
        {
            if (!pnlContenedor.Visible || !ServicioDesgloseService.EsServicioAplicableRapido(idServicio))
                return null;

            return ServicioDesgloseService.DeserializarYRecalcular(hfDesgloseJson.Value, idServicio, precioPrincipalFallback);
        }

        public decimal ObtenerTotalAdicionalesCobrables(int idServicio, decimal precioPrincipal)
        {
            var dto = ObtenerDesgloseValidado(idServicio, precioPrincipal);
            return dto != null ? dto.TotalAdicionalesCobrables : 0m;
        }
    }
}
