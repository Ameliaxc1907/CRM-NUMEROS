using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Web;
using System.Xml.Linq;

namespace AspxMvc.Clases
{
    internal static class SriComprobantesXmlCache
    {
        internal static string ObtenerDirectorioTrabajo(string usuario)
        {
            string nombreSeguro = new string((usuario ?? string.Empty)
                .Where(c => char.IsLetterOrDigit(c) || c == '_' || c == '-')
                .ToArray());
            if (string.IsNullOrWhiteSpace(nombreSeguro))
                nombreSeguro = "sri";

            string basePath = HttpRuntime.AppDomainAppPath ?? AppDomain.CurrentDomain.BaseDirectory;
            string directorio = Path.Combine(basePath, "App_Data", "SriRecibidos", nombreSeguro);
            if (!Directory.Exists(directorio))
                Directory.CreateDirectory(directorio);
            return directorio;
        }

        internal static SriComprobante ConstruirComprobanteDesdeArchivo(string xmlPath)
        {
            if (string.IsNullOrWhiteSpace(xmlPath) || !File.Exists(xmlPath))
                return null;

            try
            {
                XDocument doc = XmlLecturaSegura.CargarXDocumentDesdeArchivoSeguro(xmlPath);
                XElement raiz = doc.Root;
                if (raiz == null)
                    return null;

                SriComprobante comprobante = new SriComprobante
                {
                    NumeroAutorizacion = Path.GetFileNameWithoutExtension(xmlPath),
                    XmlLink = xmlPath
                };

                switch (raiz.Name.LocalName.ToLowerInvariant())
                {
                    case "factura":
                        comprobante.TipoDocumento = "Factura";
                        comprobante.FacturaCabezera = ParsearFactura(raiz);
                        comprobante.RazonSocial = comprobante.FacturaCabezera == null || comprobante.FacturaCabezera.InfoTributariaFactura == null
                            ? string.Empty
                            : comprobante.FacturaCabezera.InfoTributariaFactura.RazonSocial;
                        comprobante.FechaEmision = comprobante.FacturaCabezera == null || comprobante.FacturaCabezera.InfoFactura == null
                            ? string.Empty
                            : comprobante.FacturaCabezera.InfoFactura.FechaEmision;
                        comprobante.Total = ParseDecimal(Texto(Hijo(raiz, "infoFactura"), "importeTotal"));
                        CompletarCamposPlanoComprobante(comprobante, raiz);
                        break;

                    case "notacredito":
                        comprobante.TipoDocumento = "Nota de credito";
                        comprobante.comNotaCredito = ParsearNotaCredito(raiz);
                        comprobante.RazonSocial = comprobante.comNotaCredito == null || comprobante.comNotaCredito.InfoTributaria == null
                            ? string.Empty
                            : comprobante.comNotaCredito.InfoTributaria.RazonSocial;
                        comprobante.FechaEmision = comprobante.comNotaCredito == null || comprobante.comNotaCredito.InfoNotaCredito == null
                            ? string.Empty
                            : comprobante.comNotaCredito.InfoNotaCredito.FechaEmision;
                        comprobante.Total = ParseDecimal(Texto(Hijo(raiz, "infoNotaCredito"), "valorModificacion"));
                        CompletarCamposPlanoComprobante(comprobante, raiz);
                        break;

                    case "comprobanteretencion":
                        comprobante.TipoDocumento = "Comprobante de retencion";
                        comprobante.comRetencion = ParsearRetencion(raiz);
                        comprobante.RazonSocial = comprobante.comRetencion == null || comprobante.comRetencion.InfoTributaria == null
                            ? string.Empty
                            : string.IsNullOrWhiteSpace(comprobante.comRetencion.InfoTributaria.RazonSocial)
                                ? comprobante.comRetencion.InfoTributaria.NombreComercial
                                : comprobante.comRetencion.InfoTributaria.RazonSocial;
                        comprobante.FechaEmision = comprobante.comRetencion == null || comprobante.comRetencion.InfoCompRetencion == null
                            ? string.Empty
                            : comprobante.comRetencion.InfoCompRetencion.FechaEmision;
                        comprobante.Total = (comprobante.comRetencion == null || comprobante.comRetencion.Impuestos == null || comprobante.comRetencion.Impuestos.Impuesto == null)
                            ? 0m
                            : comprobante.comRetencion.Impuestos.Impuesto.Sum(x => ParseDecimal(x == null ? string.Empty : x.ValorRetenido));
                        CompletarCamposPlanoComprobante(comprobante, raiz);
                        break;

                    default:
                        return ConstruirComprobanteFallback(xmlPath);
                }

                return comprobante;
            }
            catch
            {
                return ConstruirComprobanteFallback(xmlPath);
            }
        }

        static SriComprobante ConstruirComprobanteFallback(string xmlPath)
        {
            try
            {
                string contenido = File.ReadAllText(xmlPath, Encoding.UTF8);
                string lower = contenido.ToLowerInvariant();
                string tipo = lower.Contains("<factura") ? "Factura"
                    : lower.Contains("<notacredito") ? "Nota de credito"
                    : lower.Contains("<comprobanteretencion") ? "Comprobante de retencion"
                    : "Documento";

                SriComprobante comprobante = new SriComprobante
                {
                    RucEmisor = ExtraerTagPlano(contenido, "ruc"),
                    Identificacion = ExtraerTagPlano(contenido, "identificacionComprador"),
                    NumeroAutorizacion = Path.GetFileNameWithoutExtension(xmlPath),
                    XmlLink = xmlPath,
                    TipoDocumento = tipo,
                    NumeroDocumento = ExtraerTagPlano(contenido, "secuencial"),
                    RazonSocial = ExtraerTagPlano(contenido, "razonSocial"),
                    FechaEmision = ExtraerTagPlano(contenido, "fechaEmision"),
                    Concepto = ExtraerTagPlano(contenido, "descripcion"),
                    Total = ParseDecimal(ExtraerTagPlano(contenido, "importeTotal"))
                };

                if (string.IsNullOrWhiteSpace(comprobante.Identificacion))
                    comprobante.Identificacion = comprobante.RucEmisor;

                return comprobante;
            }
            catch
            {
                return null;
            }
        }

        static string ExtraerTagPlano(string contenido, string tag)
        {
            Match match = Regex.Match(contenido, "<" + tag + ">(.*?)</" + tag + ">", RegexOptions.IgnoreCase | RegexOptions.Singleline);
            return match.Success ? WebUtility.HtmlDecode(match.Groups[1].Value).Trim() : string.Empty;
        }

        static SriFacturaXml ParsearFactura(XElement raiz)
        {
            XElement infoTrib = Hijo(raiz, "infoTributaria");
            XElement infoFactura = Hijo(raiz, "infoFactura");
            XElement detalle = Hijo(Hijo(raiz, "detalles"), "detalle");
            XElement totalImpuesto = Hijo(Hijo(infoFactura, "totalConImpuestos"), "totalImpuesto");

            return new SriFacturaXml
            {
                InfoTributariaFactura = new SriInfoTributariaFactura
                {
                    RazonSocial = Texto(infoTrib, "razonSocial"),
                    Ruc = Texto(infoTrib, "ruc"),
                    Estab = Texto(infoTrib, "estab"),
                    PtoEmi = Texto(infoTrib, "ptoEmi"),
                    Secuencial = Texto(infoTrib, "secuencial")
                },
                InfoFactura = new SriInfoFactura
                {
                    FechaEmision = Texto(infoFactura, "fechaEmision"),
                    TotalSinImpuestos = Texto(infoFactura, "totalSinImpuestos"),
                    TotalConImpuestos = new SriTotalConImpuestosFactura
                    {
                        TotalImpuesto = totalImpuesto == null ? null : new SriTotalImpuestoFactura
                        {
                            BaseImponible = Texto(totalImpuesto, "baseImponible"),
                            Tarifa = Texto(totalImpuesto, "tarifa"),
                            Valor = Texto(totalImpuesto, "valor")
                        }
                    }
                },
                DetallesFactura = new SriDetallesFactura
                {
                    DetalleFacturas = detalle == null
                        ? new List<SriDetalleFactura>()
                        : new List<SriDetalleFactura> { new SriDetalleFactura { Descripcion = Texto(detalle, "descripcion") } }
                }
            };
        }

        static SriNotaCredito ParsearNotaCredito(XElement raiz)
        {
            XElement infoTrib = Hijo(raiz, "infoTributaria");
            XElement infoNota = Hijo(raiz, "infoNotaCredito");
            IEnumerable<XElement> impuestos = Hijos(Hijo(infoNota, "totalConImpuestos"), "totalImpuesto");
            XElement detalle = Hijo(Hijo(raiz, "detalles"), "detalle");

            return new SriNotaCredito
            {
                InfoTributaria = new SriInfoTributariaNotaCredito
                {
                    RazonSocial = Texto(infoTrib, "razonSocial"),
                    Ruc = Texto(infoTrib, "ruc"),
                    Estab = Texto(infoTrib, "estab"),
                    PtoEmi = Texto(infoTrib, "ptoEmi"),
                    Secuencial = Texto(infoTrib, "secuencial")
                },
                InfoNotaCredito = new SriInfoNotaCredito
                {
                    FechaEmision = Texto(infoNota, "fechaEmision"),
                    NumDocModificado = Texto(infoNota, "numDocModificado"),
                    TotalSinImpuestos = Texto(infoNota, "totalSinImpuestos"),
                    Motivo = Texto(infoNota, "motivo"),
                    TotalConImpuestos = new SriTotalConImpuestosNotaCredito
                    {
                        TotalImpuesto = impuestos.Select(x => new SriTotalImpuestoNotaCredito
                        {
                            BaseImponible = Texto(x, "baseImponible"),
                            Valor = Texto(x, "valor")
                        }).ToList()
                    }
                },
                Detalles = new SriDetallesNotaCredito
                {
                    Detalle = detalle == null
                        ? new List<SriDetalleNotaCredito>()
                        : new List<SriDetalleNotaCredito> { new SriDetalleNotaCredito { Descripcion = Texto(detalle, "descripcion") } }
                }
            };
        }

        static SriComprobanteRetencion ParsearRetencion(XElement raiz)
        {
            XElement infoTrib = Hijo(raiz, "infoTributaria");
            XElement infoComp = Hijo(raiz, "infoCompRetencion");
            IEnumerable<XElement> impuestos = Hijos(Hijo(raiz, "impuestos"), "impuesto");

            return new SriComprobanteRetencion
            {
                InfoTributaria = new SriInfoTributariaRetencion
                {
                    RazonSocial = Texto(infoTrib, "razonSocial"),
                    NombreComercial = Texto(infoTrib, "nombreComercial"),
                    Ruc = Texto(infoTrib, "ruc"),
                    Estab = Texto(infoTrib, "estab"),
                    PtoEmi = Texto(infoTrib, "ptoEmi"),
                    Secuencial = Texto(infoTrib, "secuencial")
                },
                InfoCompRetencion = new SriInfoCompRetencion
                {
                    FechaEmision = Texto(infoComp, "fechaEmision")
                },
                Impuestos = new SriImpuestosRetencion
                {
                    Impuesto = impuestos.Select(x => new SriImpuestoRetencion
                    {
                        Codigo = Texto(x, "codigo"),
                        BaseImponible = Texto(x, "baseImponible"),
                        PorcentajeRetener = Texto(x, "porcentajeRetener"),
                        ValorRetenido = Texto(x, "valorRetenido"),
                        NumDocSustento = Texto(x, "numDocSustento")
                    }).ToList()
                }
            };
        }

        static void CompletarCamposPlanoComprobante(SriComprobante comprobante, XElement raiz)
        {
            if (comprobante == null || raiz == null)
                return;

            string nombre = raiz.Name.LocalName.ToLowerInvariant();
            if (nombre == "factura")
            {
                XElement infoTrib = Hijo(raiz, "infoTributaria");
                XElement infoFactura = Hijo(raiz, "infoFactura");
                List<XElement> impuestos = Hijos(Hijo(infoFactura, "totalConImpuestos"), "totalImpuesto").ToList();
                List<string> conceptos = Hijos(Hijo(raiz, "detalles"), "detalle")
                    .Select(a => Texto(a, "descripcion"))
                    .Where(a => !string.IsNullOrWhiteSpace(a))
                    .Distinct()
                    .ToList();

                comprobante.RucEmisor = Texto(infoTrib, "ruc");
                comprobante.RazonSocial = Texto(infoTrib, "razonSocial");
                comprobante.Identificacion = Texto(infoFactura, "identificacionComprador");
                comprobante.Serie = Texto(infoTrib, "estab") + Texto(infoTrib, "ptoEmi");
                comprobante.NumeroDocumento = Texto(infoTrib, "secuencial");
                comprobante.NumeroFacturaVisible = FormatearNumeroVisible(Texto(infoTrib, "estab"), Texto(infoTrib, "ptoEmi"), Texto(infoTrib, "secuencial"));
                comprobante.FechaEmision = Texto(infoFactura, "fechaEmision");
                comprobante.ConceptosDetalle = conceptos;
                comprobante.Concepto = LimitarTexto(string.Join(" | ", conceptos.Where(a => !string.IsNullOrWhiteSpace(a)).ToArray()), 150);
                comprobante.ImpuestosDocumento = impuestos.Select(a => new SriImpuestoDocumento
                {
                    CodigoPorcentaje = Texto(a, "codigoPorcentaje"),
                    BaseImponible = ParseDecimal(Texto(a, "baseImponible")),
                    Valor = ParseDecimal(Texto(a, "valor")),
                    Tarifa = ObtenerTarifaDesdeCodigoPorcentaje(Texto(a, "codigoPorcentaje"))
                }).ToList();
                comprobante.BaseCero = comprobante.ImpuestosDocumento.Where(a => a.CodigoPorcentaje == "0" || a.Tarifa == 0m).Sum(a => a.BaseImponible);
                comprobante.BaseIva = comprobante.ImpuestosDocumento.Where(a => a.CodigoPorcentaje != "0" && a.Tarifa > 0m).Sum(a => a.BaseImponible);
                comprobante.Iva = comprobante.ImpuestosDocumento.Where(a => a.CodigoPorcentaje != "0" && a.Tarifa > 0m).Sum(a => a.Valor);
                return;
            }

            if (nombre == "notacredito")
            {
                XElement infoTrib = Hijo(raiz, "infoTributaria");
                XElement infoNota = Hijo(raiz, "infoNotaCredito");
                List<XElement> impuestos = Hijos(Hijo(infoNota, "totalConImpuestos"), "totalImpuesto").ToList();
                List<string> conceptos = Hijos(Hijo(raiz, "detalles"), "detalle")
                    .Select(a => Texto(a, "descripcion"))
                    .Where(a => !string.IsNullOrWhiteSpace(a))
                    .Distinct()
                    .ToList();
                string motivo = Texto(infoNota, "motivo");

                comprobante.RucEmisor = Texto(infoTrib, "ruc");
                comprobante.RazonSocial = Texto(infoTrib, "razonSocial");
                comprobante.Identificacion = Texto(infoNota, "identificacionComprador");
                comprobante.Serie = Texto(infoTrib, "estab") + Texto(infoTrib, "ptoEmi");
                comprobante.NumeroDocumento = Texto(infoTrib, "secuencial");
                comprobante.NumeroFacturaVisible = FormatearNumeroVisible(Texto(infoTrib, "estab"), Texto(infoTrib, "ptoEmi"), Texto(infoTrib, "secuencial"));
                comprobante.FechaEmision = Texto(infoNota, "fechaEmision");
                comprobante.ConceptosDetalle = conceptos;
                comprobante.Concepto = LimitarTexto(string.IsNullOrWhiteSpace(motivo) ? string.Join(" | ", conceptos.ToArray()) : motivo, 150);
                comprobante.ImpuestosDocumento = impuestos.Select(a => new SriImpuestoDocumento
                {
                    CodigoPorcentaje = "NC",
                    BaseImponible = ParseDecimal(Texto(a, "baseImponible")),
                    Valor = ParseDecimal(Texto(a, "valor")),
                    Tarifa = 0m
                }).ToList();
                comprobante.BaseCero = 0m;
                comprobante.BaseIva = comprobante.ImpuestosDocumento.Sum(a => a.BaseImponible);
                comprobante.Iva = comprobante.ImpuestosDocumento.Sum(a => a.Valor);
                return;
            }

            if (nombre == "comprobanteretencion")
            {
                XElement infoTrib = Hijo(raiz, "infoTributaria");
                XElement infoComp = Hijo(raiz, "infoCompRetencion");

                comprobante.RucEmisor = Texto(infoTrib, "ruc");
                comprobante.RazonSocial = string.IsNullOrWhiteSpace(Texto(infoTrib, "razonSocial"))
                    ? Texto(infoTrib, "nombreComercial")
                    : Texto(infoTrib, "razonSocial");
                comprobante.Identificacion = Texto(infoComp, "identificacionSujetoRetenido");
                comprobante.Serie = Texto(infoTrib, "estab") + Texto(infoTrib, "ptoEmi");
                comprobante.NumeroDocumento = Texto(infoTrib, "secuencial");
                comprobante.NumeroFacturaVisible = FormatearNumeroVisible(Texto(infoTrib, "estab"), Texto(infoTrib, "ptoEmi"), Texto(infoTrib, "secuencial"));
                comprobante.FechaEmision = Texto(infoComp, "fechaEmision");
                comprobante.ConceptosDetalle = new List<string>();
                comprobante.Concepto = string.Empty;
                comprobante.ImpuestosDocumento = new List<SriImpuestoDocumento>();
                comprobante.BaseCero = 0m;
                comprobante.BaseIva = 0m;
                comprobante.Iva = 0m;
            }

            if (string.IsNullOrWhiteSpace(comprobante.Identificacion))
                comprobante.Identificacion = comprobante.RucEmisor;
        }

        static string FormatearNumeroVisible(string estab, string ptoEmi, string secuencial)
        {
            if (string.IsNullOrWhiteSpace(estab) && string.IsNullOrWhiteSpace(ptoEmi) && string.IsNullOrWhiteSpace(secuencial))
                return string.Empty;

            return (estab ?? string.Empty) + "-" + (ptoEmi ?? string.Empty) + "-" + (secuencial ?? string.Empty);
        }

        static string LimitarTexto(string valor, int maximo)
        {
            string limpio = (valor ?? string.Empty).Trim();
            return limpio.Length <= maximo ? limpio : limpio.Substring(0, maximo);
        }

        static decimal ObtenerTarifaDesdeCodigoPorcentaje(string codigoPorcentaje)
        {
            switch ((codigoPorcentaje ?? string.Empty).Trim())
            {
                case "0": return 0m;
                case "2": return 12m;
                case "4": return 15m;
                case "5": return 5m;
                case "8": return 8m;
                case "10": return 13m;
                case "3610": return 20m;
                default: return 0m;
            }
        }

        static XElement Hijo(XElement padre, string nombre)
        {
            return padre == null
                ? null
                : padre.Elements().FirstOrDefault(x => string.Equals(x.Name.LocalName, nombre, StringComparison.OrdinalIgnoreCase));
        }

        static IEnumerable<XElement> Hijos(XElement padre, string nombre)
        {
            return padre == null
                ? Enumerable.Empty<XElement>()
                : padre.Elements().Where(x => string.Equals(x.Name.LocalName, nombre, StringComparison.OrdinalIgnoreCase));
        }

        static string Texto(XElement padre, string nombre)
        {
            XElement hijo = Hijo(padre, nombre);
            return hijo == null ? string.Empty : hijo.Value;
        }

        static decimal ParseDecimal(string valor)
        {
            decimal numero;
            return decimal.TryParse((valor ?? string.Empty).Trim(), NumberStyles.Any, CultureInfo.InvariantCulture, out numero)
                ? numero
                : 0m;
        }
    }
}
