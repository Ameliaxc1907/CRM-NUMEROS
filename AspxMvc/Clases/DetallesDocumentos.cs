using System.Data;
namespace AspxMvc.Clases
{
    public class DetallesDocumentos
    {
        Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities();
        valida v = new valida();
        public DataTable filldata()
        {
            DataTable dt = new DataTable();
            dt.Columns.Add("Código", typeof(string));
            dt.Columns.Add("Concepto", typeof(string));
            dt.Columns.Add("Cantidad", typeof(string));
            dt.Columns.Add("Precio Unitario", typeof(string));
            dt.Columns.Add("Dscto", typeof(string));
            dt.Columns.Add("Valor Neto", typeof(string));
            dt.Columns.Add("COD. IMP.", typeof(string));
            dt.Columns.Add("% IMP.", typeof(string));
            dt.Columns.Add("Tarifa", typeof(string));
            dt.Columns.Add("Costo", typeof(string));
            dt.Columns.Add("ValorIva", typeof(string));
            dt.Columns.Add("Barras", typeof(string));
            dt.Columns.Add("Comisión Vendedor", typeof(string));
            dt.Columns.Add("Por Pagar Empresa", typeof(string));
            dt.Columns.Add("Id Vendedor", typeof(int));
            dt.Columns.Add("Id Empresa", typeof(int));
            dt.Columns.Add("tipoCalculoIva", typeof(string));
            dt.Columns.Add("lote", typeof(string));
            dt.Columns.Add("fechaCaduca", typeof(string));
            return dt;
        }
        public DataTable agregar(string producto, string cantidad, string det1, string det2, string precio,
           string dscto, string total, string codImp, string porImp, bool nuevo, string valorIva, DataTable dt, string costo, string tipoCalculoIva, string tipoDescuento, string barras, string comisionVen, string comisionEmp, string tipoComisionVen, string tipoComisionEmp, int idVendedor, int idEmpresa, string lote, string fechaCaduca)
        {
            string valorIvaCalculo = "0";

            if (tipoCalculoIva == "incluido")
            {
                if (v.validaNum(valorIva) > 0)
                {
                    precio = (decimal.Round((v.validaNum(precio) / ((v.validaNum(valorIva) / 100) + 1)), 2)).ToString();
                }
            }

            if (v.validaNum(dscto) != 0)
            {
                if (tipoDescuento == "Porcentaje")
                {

                    if (v.validaNum(valorIva) > 0)
                    {
                        if (tipoCalculoIva == "incluido")
                        {
                            dscto = (decimal.Round(v.validaNum(cantidad) * (v.validaNum(dscto) / 100) * v.validaNum(precio), 2)).ToString();

                        }
                        else
                        {
                            dscto = (v.validaNum(precio) * v.validaNum(cantidad) - v.validaNum(total)).ToString();
                        }
                    }
                    else
                    {
                        dscto = (v.validaNum(precio) * v.validaNum(cantidad) - v.validaNum(total)).ToString();
                    }
                }

            }
            else
            {
                dscto = "0.00";
            }

            if (v.validaNum(comisionEmp) != 0)
            {
                if (tipoComisionEmp == "Porcentaje")
                {
                    comisionEmp = (decimal.Round(v.validaNum(precio) * v.validaNum(cantidad) * v.validaNum(comisionEmp) / 100, 2)).ToString();
                }
            }
            else
            {
                comisionEmp = "0.00";
            }
            if (v.validaNum(valorIva) > 0)
            {
                //if (tipoCalculoIva == "incluido")
                //{
                //    totalIvaCalculo = v.validaNum(total);
                //    total = (decimal.Round(v.validaNum(total) / ((v.validaNum(valorIva) / 100) + 1), 2)).ToString();
                //    valorIvaCalculo = (totalIvaCalculo - v.validaNum(total)).ToString();
                //    precio = (decimal.Round(v.validaNum(precio) - v.validaNum(valorIvaCalculo) / v.validaNumInt(cantidad), 2)).ToString();
                total = (decimal.Round((v.validaNum(precio) * v.validaNum(cantidad)) - v.validaNum(dscto), 2)).ToString();
                //    valorIvaCalculo = (decimal.Round(v.validaNum(total) * v.validaNum(valorIva) / 100, 2)).ToString();
                //}
                //else
                //{
                valorIvaCalculo = (decimal.Round(v.validaNum(total) * v.validaNum(valorIva) / 100, 2)).ToString();
                //}
            }
            if (v.validaNum(comisionVen) != 0)
            {
                //if (tipoComisionVen == "Porcentaje")
                //{
                comisionVen = (decimal.Round(v.validaNum(total) * v.validaNum(comisionVen) / 100, 2)).ToString();
                //}
            }
            else
            {
                comisionVen = "0.00";
            }
            if (nuevo == true)
            {
                dt = filldata();
            }
            DataRow Row1;
            Row1 = dt.NewRow();
            Row1["Código"] = producto;
            Row1["Concepto"] = det1 + " " + det2;
            Row1["Cantidad"] = cantidad;
            Row1["Precio Unitario"] = v.validaNum(precio).ToString();
            Row1["Dscto"] = dscto;
            Row1["Valor Neto"] = v.validaNum(total).ToString();
            Row1["COD. IMP."] = codImp;
            Row1["% IMP."] = porImp;
            Row1["Tarifa"] = valorIva;
            Row1["ValorIva"] = valorIvaCalculo;
            Row1["Costo"] = costo;
            Row1["Barras"] = barras;
            Row1["Comisión Vendedor"] = comisionVen;
            Row1["Por Pagar Empresa"] = comisionEmp;
            Row1["Id Vendedor"] = idVendedor;
            Row1["Id Empresa"] = idEmpresa;
            Row1["tipoCalculoIva"] = tipoCalculoIva;
            //Row1["lote"] = lote;
            //Row1["fechaCaduca"] = fechaCaduca;
            dt.Rows.Add(Row1);
            return dt;

        }
    }
}