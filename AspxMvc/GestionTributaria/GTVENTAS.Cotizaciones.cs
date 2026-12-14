using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Data.SqlClient;
using System.Globalization;
using System.Linq;
using System.Web.Script.Serialization;
using AspxMvc.Datos;
using AspxMvc.GestionTributaria;

namespace AspxMvc
{
    public partial class GTVENTAS
    {
        private const string RutaRepositorioCotizaciones = "~/GestionTributaria/RepositorioCotizaciones.aspx";

        private int IdLineaCotizada { get { return Convert.ToInt32(ViewState["IdLineaCotizada"] ?? 0); } }
        private int[] LineasCotizadas { get { return ViewState["LineasCotizadas"] as int[] ?? new int[0]; } }
        private GTCLIENTESSERVICIOS lineaCotizada;

        private GTCLIENTESSERVICIOS ObtenerLineaCotizada()
        {
            if (IdLineaCotizada <= 0)
                return null;
            if (lineaCotizada == null)
                lineaCotizada = db.GTCLIENTESSERVICIOS.AsNoTracking().SingleOrDefault(a => a.sec == IdLineaCotizada);
            return lineaCotizada;
        }

        private static IQueryable<GTCLIENTESSERVICIOS> LineasPorNumero(
            DB_9AE444_facturacionAvEntities contexto, int? cliente, string numero)
        {
            string normalizado = numero.Trim().ToUpperInvariant();
            return contexto.GTCLIENTESSERVICIOS.Where(a => a.idCliente == cliente
                && (a.NumCotizacion ?? "").Trim().ToUpper() == normalizado
                && (a.estado ?? "").Trim().ToUpper() == "COTIZACION"
                && (a.estadoEliminado ?? "").Trim().ToUpper() != "SI");
        }

        private static bool LineaConvertida(GTCLIENTESSERVICIOS linea)
        {
            return linea.vendido == true
                || NormalizarTextoCotizacion(linea.estadoAprobado) == "CONVERTIDA"
                || NormalizarTextoCotizacion(linea.aprobacion).StartsWith("CONVERTIDA", StringComparison.Ordinal);
        }

        private static List<GTCLIENTESSERVICIOS> CargarLineasParaConvertir(
            DB_9AE444_facturacionAvEntities contexto, int idCotizacion)
        {
            var origen = contexto.GTCLIENTESSERVICIOS.SingleOrDefault(a => a.sec == idCotizacion);
            if (origen == null || string.IsNullOrWhiteSpace(origen.NumCotizacion))
                throw new CotizacionNoDisponibleException();

            var lineas = LineasPorNumero(contexto, origen.idCliente, origen.NumCotizacion)
                .Where(a => a.OportunidadId == origen.OportunidadId).OrderBy(a => a.sec).ToList();
            if (!lineas.Any(a => a.sec == idCotizacion))
                throw new CotizacionNoDisponibleException();

            return lineas.Where(a => !LineaConvertida(a)).ToList();
        }

        private static void ValidarServicioCotizadoParaConversion(
            DB_9AE444_facturacionAvEntities contexto, IList<GTCLIENTESSERVICIOS> lineas)
        {
            var ids = lineas.Select(a => a.idServicio.GetValueOrDefault()).Distinct().ToList();
            var catalogo = contexto.GTSERVICIOS.Where(a => ids.Contains(a.idServicio))
                .Select(a => new { a.idServicio, a.descripcion }).ToDictionary(a => a.idServicio, a => a.descripcion);
            foreach (var linea in lineas)
            {
                int servicioId = linea.idServicio.GetValueOrDefault();
                string nombre;
                if (NormalizarTextoCotizacion(linea.estadoAprobado) == "RECHAZADO"
                    || NormalizarTextoCotizacion(linea.aprobacion).StartsWith("RECHAZAD", StringComparison.Ordinal))
                    throw new InvalidOperationException("La cotización contiene un servicio rechazado.");
                if (!catalogo.TryGetValue(servicioId, out nombre) || EsServicioRetiradoComercial(nombre))
                    throw new InvalidOperationException("La cotización incluye un servicio que ya no está disponible para nuevas ventas.");
                if (OrdenesDevolucionesService.EsServicioDevolucionId(servicioId))
                    throw new InvalidOperationException(nombre + " debe tramitarse desde Venta Devoluciones, con el preanálisis o la gestión que corresponda.");
                if (linea.total.GetValueOrDefault() <= 0)
                    throw new InvalidOperationException(nombre + " no tiene un precio acordado válido.");
            }

            var origen = lineas[0];
            bool tieneOrden = contexto.Database.SqlQuery<int>(@"
                SELECT TOP (1) q.sec
                  FROM dbo.GTORDENESDEVOLUCIONES od
                  JOIN dbo.GTCLIENTESSERVICIOS q ON q.sec = od.VentaId
                 WHERE q.idCliente = @cliente AND UPPER(LTRIM(RTRIM(q.NumCotizacion))) = @numero
                   AND (q.OportunidadId = @oportunidad OR (q.OportunidadId IS NULL AND @oportunidad IS NULL))
                   AND UPPER(LTRIM(RTRIM(q.estado))) = 'COTIZACION'
                   AND ISNULL(q.estadoEliminado, '') <> 'SI'",
                new SqlParameter("@cliente", origen.idCliente.GetValueOrDefault()),
                new SqlParameter("@numero", origen.NumCotizacion.Trim().ToUpperInvariant()),
                new SqlParameter("@oportunidad", System.Data.SqlDbType.Int)
                {
                    Value = (object)origen.OportunidadId ?? DBNull.Value
                }).Any();
            if (tieneOrden)
                throw new InvalidOperationException("La cotización ya está vinculada a una orden de devoluciones.");
        }

        private static string RevisionLineaCotizada(GTCLIENTESSERVICIOS linea)
        {
            return new JavaScriptSerializer().Serialize(new
            {
                linea.sec, linea.idCliente, linea.idServicio, linea.NumCotizacion, linea.OportunidadId,
                linea.estado, linea.estadoEliminado, linea.estadoAprobado, linea.aprobacion, linea.vendido,
                linea.valor, linea.iva, linea.total, linea.rebaja, linea.cargoExtra, linea.porcentajeIva,
                linea.cantidad, linea.anticipo, linea.condicionesPago, linea.TasaDevolucion, linea.valorReclamo,
                linea.lineaServicio, linea.Detalle, linea.Especificaciones, linea.institucion, linea.proceso,
                linea.FechaVenta, linea.FechaEntrega, linea.periodicidad, linea.anio, linea.mes, linea.anioHasta,
                linea.mesHasta, linea.idUser, linea.idVendedor1, linea.idVendedor2, linea.idEjecutivoCuenta,
                linea.asignacionUsuario, linea.asignacionNovedades
            });
        }

        private bool CargarLineaCotizada(GTCLIENTESSERVICIOS linea, int indice)
        {
            LimpiarCamposServicioActual(false);
            LimpiarPeriodicidadComercialTemporal();
            cargaCondiciones();
            ddlProveedorFacturacionElectronica.ClearSelection();
            txtOtroProveedorFacturacion.Text = string.Empty;
            hfPatrimonialLoadedFor.Value = "";
            hfPatrimonialData.Value = "[]";
            ViewState["IdLineaCotizada"] = linea.sec;
            ViewState["RevisionLineaCotizada"] = RevisionLineaCotizada(linea);
            lineaCotizada = linea;
            cargaServicio(linea.sec);
            if (v.validaNumInt(lblIdServicio.Text) <= 0)
                return false;

            lblNumProceso.Text = linea.NumCotizacion.Trim();
            ViewState["PrioridadLegalCotizada"] = ddlLegalPrioridad.SelectedIndex > 0;
            lblIdVenta.Text = lblPago.Text = string.Empty;
            AplicarBloqueoCotizacion();
            Button1.Visible = Button2.Visible = Button3.Visible = btnAgregarOtroServicio.Visible = false;
            RadGrid1.Visible = RadGrid2.Visible = RadGrid3.Visible = false;
            LinkButton2.Visible = false;
            Button4.Visible = true;
            Button4.Text = indice + 1 == LineasCotizadas.Length ? "Generar venta" : "Revisar siguiente servicio";
            nuevo.Text = "Volver a cotizaciones";
            lblModoVenta.Text = "Cotización aceptada por el cliente";
            lblTituloVenta.Text = "Nueva venta desde cotización";
            lblMensaje.Text = "Cotización " + Server.HtmlEncode(linea.NumCotizacion) + " · Servicio "
                + (indice + 1).ToString(CultureInfo.InvariantCulture) + " de "
                + LineasCotizadas.Length.ToString(CultureInfo.InvariantCulture)
                + ". Revise los datos de la venta. Se conservará el precio acordado.";
            return true;
        }

        private void AplicarBloqueoCotizacion()
        {
            txtNombreC.Enabled = ddlServicios.Enabled = ddlServicioLinea.Enabled = ddlServiciosPeriodicos.Enabled = false;
            txtCotizacion.ReadOnly = txtCantidad.ReadOnly = txtValorSolicitar.ReadOnly = true;
            lblNumProceso.ReadOnly = true;
            txtDescuento.ReadOnly = txtExtra.ReadOnly = txtTasa.ReadOnly = txtValorReclamo.ReadOnly = true;
            ddlIva.Enabled = false;
            ddlLegalPrioridad.Enabled = !Convert.ToBoolean(ViewState["PrioridadLegalCotizada"] ?? false);
        }

        private bool PrepararConversionCotizacion(out List<VentaServicioPendiente> servicios)
        {
            servicios = new List<VentaServicioPendiente>(ServiciosPendientes);
            var linea = ObtenerLineaCotizada();
            if (linea == null || servicios.Count >= LineasCotizadas.Length
                || LineasCotizadas[servicios.Count] != linea.sec
                || !PuedeUsarCotizacion(linea)
                || !string.Equals(RevisionLineaCotizada(linea), ViewState["RevisionLineaCotizada"] as string, StringComparison.Ordinal)
                || ObtenerClienteIdActualFormulario() != linea.idCliente
                || v.validaNumInt(ddlServicios.SelectedValue) != linea.idServicio)
            {
                mostrarMensaje("LA COTIZACIÓN CAMBIÓ. VUELVA AL REPOSITORIO Y ÁBRALA NUEVAMENTE.");
                return false;
            }

            lblNumProceso.Text = linea.NumCotizacion.Trim();
            VentaServicioPendiente servicio;
            if (!CapturarServicioActual(out servicio, true))
                return false;
            if (EsFacturacionElectronicaSeleccionada())
            {
                int? facturas = VentaRevisionService.Obtener(linea.sec).CantidadFacturasEmitir;
                if (facturas.GetValueOrDefault() > 0 && facturas != servicio.CantidadFacturasEmitir)
                {
                    mostrarMensaje("CONSERVE LA CANTIDAD DE FACTURAS ACORDADA EN LA COTIZACIÓN.");
                    return false;
                }
            }
            servicio.CotizacionId = linea.sec;
            servicio.RevisionCotizacion = RevisionLineaCotizada(linea);
            servicio.NumCotizacion = linea.NumCotizacion;
            servicio.Cantidad = Math.Max(1, linea.cantidad);
            servicio.Precio = ObtenerPrecioUnitarioCotizacion(linea, servicio.Cantidad);
            servicio.DescuentoPorcentaje = v.validaNum(linea.rebaja);
            servicio.CargoExtra = linea.cargoExtra.GetValueOrDefault();
            servicio.PorcentajeIva = linea.porcentajeIva.GetValueOrDefault();
            servicio.Iva = linea.iva.GetValueOrDefault();
            servicio.Total = linea.total.GetValueOrDefault();
            servicio.Saldo = servicio.Total - servicio.Anticipo;
            servicio.TasaDevolucion = linea.TasaDevolucion.GetValueOrDefault();
            servicio.ValorReclamo = linea.valorReclamo.GetValueOrDefault();
            servicios.Add(servicio);

            if (servicios.Count == LineasCotizadas.Length)
                return true;

            int siguienteId = LineasCotizadas[servicios.Count];
            var siguiente = db.GTCLIENTESSERVICIOS.AsNoTracking().SingleOrDefault(a => a.sec == siguienteId);
            if (siguiente == null || !PuedeUsarCotizacion(siguiente) || LineaConvertida(siguiente))
            {
                mostrarMensaje("LA COTIZACIÓN CAMBIÓ. VUELVA AL REPOSITORIO Y ÁBRALA NUEVAMENTE.");
                return false;
            }
            if (CargarLineaCotizada(siguiente, servicios.Count))
                Session[ClaveServiciosPendientes] = servicios;
            return false;
        }

        private int ConfirmarLineasCotizadas(DB_9AE444_facturacionAvEntities contexto, int origenId,
            IList<VentaServicioPendiente> servicios)
        {
            var lineas = CargarLineasParaConvertir(contexto, origenId);
            if (!lineas.Select(a => a.sec).SequenceEqual(servicios.Select(a => a.CotizacionId)))
                throw new CotizacionNoDisponibleException();

            ValidarServicioCotizadoParaConversion(contexto, lineas);
            var porId = servicios.ToDictionary(a => a.CotizacionId);
            foreach (var linea in lineas)
            {
                if (!string.Equals(RevisionLineaCotizada(linea), porId[linea.sec].RevisionCotizacion, StringComparison.Ordinal)
                    || !PuedeUsarCotizacion(linea, contexto))
                    throw new CotizacionNoDisponibleException();
                linea.estadoAprobado = "CONVERTIDA";
                linea.aprobacion = "CONVERTIDA A VENTA";
                linea.vendido = true;
            }

            return lineas[0].OportunidadId.GetValueOrDefault();
        }
    }
}
