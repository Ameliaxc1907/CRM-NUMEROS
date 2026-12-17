using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace AspxMvc.GestionTributaria
{
    internal static class ServicioAsociadoCatalogoData
    {
        private static readonly string[] ListaTributaria = new[]
        {
            "BAJA DE DEUDA TRIBUTARIA",
            "CONVENIO DE FACILIDADES DE PAGO SRI",
            "CONCILIACIÓN TRIBUTARIA",
            "ACTUALIZACIÓN DE RUC",
            "APERTURA DE RUC",
            "SUSPENSIÓN DE RUC",
            "CIERRE DE RUC",
            "REAPERTURA DE RUC",
            "GENERACIÓN Y RECUPERACIÓN DE CLAVE SRI",
            "REGISTRO Y ACTUALIZACIÓN DE CORREO ELECTRÓNICO SRI",
            "GENERACIÓN DE COMPROBANTES PARA PAGO DE MULTAS SRI",
            "ELABORACIÓN Y LLENADO DE DECLARACIÓN PATRIMONIAL",
            "PROYECCIÓN DE GASTOS PERSONALES",
            "REVISIÓN DE OFICIOS Y NOTIFICACIONES SRI",
            "COMPARECENCIA Y GESTIÓN ANTE EL SRI",
            "GESTIÓN DE PROCESOS COACTIVOS SRI",
            "GESTIÓN DE PROCESOS COACTIVOS DE TERCEROS",
            "SOLICITUD DE INFORMACIÓN PARA PAGO DE ISD",
            "GENERACIÓN DE COMPROBANTES DE PAGO ISD",
            "LLENADO DE FORMULARIOS PARA DEVOLUCIÓN DE ISD",
            "EXONERACIÓN DE MATRÍCULA VEHICULAR",
            "PAGO DE DECLARACIONES DE IVA",
            "PAGO DE DECLARACIONES DE IMPUESTO A LA RENTA",
            "LEVANTAMIENTO DE RETENCIONES EN INSTITUCIONES FINANCIERAS",
            "ASESORÍA EN DECLARACIONES TRIBUTARIAS",
            "ELABORACIÓN DE ESCRITOS PARA EL SRI",
            "ELABORACIÓN DE ESCRITOS DE JUSTIFICACIÓN DE OBLIGACIONES",
            "ELABORACIÓN DE ESCRITOS DE INICIO DE SUMARIO",
            "EMISIÓN DE FACTURAS",
            "CANCELACIÓN DE PATENTE",
            "NEGOCIACIÓN DE NOTAS DE CRÉDITO",
            "CAMBIO DE FORMA DE ACREDITACIÓN DE IMPUESTO A LA RENTA",
            "GESTIONES ADMINISTRATIVAS ANTE EL SRI",
            "INFORMES PREVIOS PARA IMPUGNACIONES TRIBUTARIAS",
            "ANÁLISIS DE OFICIOS PERSUASIVOS DEL SRI",
            "ASESORÍA SOBRE DECLARACIÓN PATRIMONIAL",
            "ASESORÍA TRIBUTARIA GENERAL",
            "CONSULTAS TRIBUTARIAS",
            "REUNIÓN DE ASESORÍA TRIBUTARIA",
            "REPORTE DE SERVICIOS CONTRATADOS",
            "DETERMINACIÓN DE OPCIONES PARA INICIO DE OPERACIONES"
        };

        private static readonly string[] ListaMunicipal = new[]
        {
            "OBTENCIÓN DE CLAVE MUNICIPAL RAET",
            "CIERRE DE PATENTE",
            "EXONERACIÓN DE IMPUESTO PREDIAL",
            "GENERACIÓN DE FORMULARIOS PARA EXONERACIÓN DE IMPUESTO PREDIAL",
            "ACTUALIZACIÓN DE CORREO ELECTRÓNICO LUAE"
        };

        private static readonly string[] ListaLaboral = new[]
        {
            "BAJA DE DÉCIMO TERCER SUELDO",
            "OBTENCIÓN Y RECUPERACIÓN DE CLAVE IESS",
            "OBTENCIÓN Y RECUPERACIÓN DE CLAVE SUT",
            "GENERACIÓN DE PLANILLAS IESS",
            "GESTIÓN DE ACUERDOS DE FACILIDADES DE PAGO IESS",
            "JUBILACIÓN POR INVALIDEZ",
            "GESTIÓN DE ACTAS DE FINIQUITO",
            "CONFIGURACIÓN DEL SISTEMA DE FACTURACIÓN CONTÍFICO",
            "SOLICITUD DE CERTIFICADOS DE GRAVÁMENES",
            "AFILIACIÓN VOLUNTARIA AL IESS",
            "OBTENCIÓN DE CLAVE DEL SISTEMA DE SALARIOS EN LÍNEA",
            "SUBROGACIÓN DE PERSONAL",
            "AVISO DE SALIDA DEL IESS",
            "ACTUALIZACIÓN DE INFORMACIÓN EN EL IESS",
            "CAMBIO DE FORMA DE ACREDITACIÓN",
            "GESTIÓN DE PRÉSTAMOS QUIROGRAFARIOS",
            "GENERACIÓN DE COMPROBANTES DE PAGO",
            "REGISTRO DE EMPLEADOS EN EL SUT",
            "ACTUALIZACIÓN DE CORREO ELECTRÓNICO",
            "CARGA DE FIRMA ELECTRÓNICA EN EL SRI",
            "IMPRESIÓN DE COMPROBANTES DE PAGO",
            "GESTIÓN DE MULTAS POR DECLARACIONES EXTEMPORÁNEAS",
            "AVISO DE ENTRADA AL IESS",
            "ELABORACIÓN DE CONTRATOS DE TRABAJO",
            "REGISTRO DE CONTRATOS DE TRABAJO",
            "ELABORACIÓN DE CARTAS DE RENUNCIA",
            "ELABORACIÓN DE ROLES DE PAGO",
            "ACTUALIZACIÓN DE BASE DE AFILIACIÓN IESS",
            "EMISIÓN DE CERTIFICADOS DE AFILIACIÓN",
            "OBTENCIÓN DE CLAVE PATRONAL IESS",
            "EMISIÓN DE NÓMINA IESS",
            "FORMALIZACIÓN LABORAL ANTE SUT E IESS",
            "GENERACIÓN DE COMPROBANTES IESS",
            "REGISTRO DE CUENTAS BANCARIAS EN IESS",
            "CÁLCULO DE SALARIOS Y JORNADAS LABORALES",
            "ACTUALIZACIÓN DE DATOS DE ACCESO AL SISTEMA DE SALARIOS EN LÍNEA",
            "SOLICITUD DE ACUMULACIÓN DE FONDOS DE RESERVA",
            "GENERACIÓN DE PLANILLAS DE GLOSA IESS",
            "REGISTRO DE CAPACITACIONES EN EL SUT",
            "REGISTRO DE CUENTAS BANCARIAS PARA DÉBITO AUTOMÁTICO DE APORTES"
        };

        public static List<ServicioAsociadoCatalogoDto> ObtenerLista(
            int idServicioPrincipal,
            Func<string, decimal?> resolverTarifaSistema)
        {
            string[] fuente;
            string linea;
            string prefijo;

            switch (idServicioPrincipal)
            {
                case ServicioDesgloseService.IdAsesoriaTributaria:
                    fuente = ListaTributaria;
                    linea = "TRIBUTARIA";
                    prefijo = "TRIB";
                    break;
                case ServicioDesgloseService.IdAsesoriaMunicipal:
                    fuente = ListaMunicipal;
                    linea = "MUNICIPAL";
                    prefijo = "MUNI";
                    break;
                case ServicioDesgloseService.IdAsesoriaLaboral:
                    fuente = ListaLaboral;
                    linea = "LABORAL";
                    prefijo = "LAB";
                    break;
                default:
                    return new List<ServicioAsociadoCatalogoDto>();
            }

            var lista = new List<ServicioAsociadoCatalogoDto>(fuente.Length);
            for (int i = 0; i < fuente.Length; i++)
            {
                string nombre = fuente[i];
                string norm = Normalizar(nombre);
                decimal? tarifa = resolverTarifaSistema != null ? resolverTarifaSistema(norm) : null;
                lista.Add(new ServicioAsociadoCatalogoDto
                {
                    IdServicio = 0,
                    CodigoCatalogo = string.Format(CultureInfo.InvariantCulture, "{0}-{1:D3}", prefijo, i + 1),
                    Descripcion = nombre,
                    Linea = linea,
                    Categoria = ClasificarCategoria(linea, norm),
                    OrigenServicio = "CATALOGO_INTERNO",
                    TieneTarifa = tarifa.HasValue && tarifa.Value > 0m,
                    PrecioSugerido = tarifa.HasValue && tarifa.Value > 0m ? tarifa.Value : 0m
                });
            }

            return lista
                .OrderBy(x => Normalizar(x.Descripcion), StringComparer.OrdinalIgnoreCase)
                .ThenBy(x => x.CodigoCatalogo, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        private static string ClasificarCategoria(string linea, string norm)
        {
            if (linea == "TRIBUTARIA")
            {
                if (norm.Contains("RUC")) return "RUC y Registro";
                if (norm.Contains("DECLARACION") || norm.Contains("PATRIMONIAL") || norm.Contains("ANEXO") || norm.Contains("GASTOS") || norm.Contains("IVA") || norm.Contains("RENTA")) return "Declaraciones y Anexos";
                if (norm.Contains("CONVENIO") || norm.Contains("FACILIDADES") || norm.Contains("PAGO") || norm.Contains("COMPROBANTE") || norm.Contains("MULTA") || norm.Contains("ISD") || norm.Contains("ACREDITACION")) return "Pagos, Convenios y Multas";
                if (norm.Contains("ESCRITO") || norm.Contains("COACTIV") || norm.Contains("IMPUGNACION") || norm.Contains("OFICIO") || norm.Contains("JUSTIFICACION") || norm.Contains("SUMARIO") || norm.Contains("NOTA DE CREDITO") || norm.Contains("NEGOCIACION")) return "Escritos, Coactivas y Notas";
                if (norm.Contains("MATRICUL") || norm.Contains("EXONERACION") || norm.Contains("PATENTE")) return "Exoneraciones y Patentes";
                return "Asesoría y Gestiones SRI";
            }

            if (linea == "MUNICIPAL")
            {
                if (norm.Contains("PREDIAL") || norm.Contains("EXONER")) return "Impuesto Predial";
                if (norm.Contains("PATENTE") || norm.Contains("LUAE")) return "Patente y LUAE";
                return "Claves Municipales";
            }

            if (linea == "LABORAL")
            {
                if (norm.Contains("IESS") || norm.Contains("IEES") || norm.Contains("PLANILLA") || norm.Contains("AFILIACION") || norm.Contains("FONDOS") || norm.Contains("JUBILACION") || norm.Contains("QUIROGRAFARIO")) return "IESS y Planillas";
                if (norm.Contains("SUT") || norm.Contains("CONTRATO") || norm.Contains("FINIQUITO") || norm.Contains("FIIQUITO") || norm.Contains("RENUNCIA") || norm.Contains("SUBROGACION") || norm.Contains("ROL DE PAGOS") || norm.Contains("SALARIO")) return "SUT, Contratos y Nómina";
                if (norm.Contains("CLAVE") || norm.Contains("CORREO") || norm.Contains("FIRMA")) return "Claves y Accesos";
                return "Gestiones y Otros";
            }

            return "General";
        }

        private static string Normalizar(string texto)
        {
            if (string.IsNullOrWhiteSpace(texto)) return string.Empty;
            string norm = texto.Trim().ToUpperInvariant().Normalize(NormalizationForm.FormD);
            var sb = new StringBuilder(norm.Length);
            foreach (char ch in norm)
            {
                if (CharUnicodeInfo.GetUnicodeCategory(ch) != UnicodeCategory.NonSpacingMark)
                    sb.Append(ch);
            }
            return sb.ToString().Normalize(NormalizationForm.FormC);
        }
    }
}
