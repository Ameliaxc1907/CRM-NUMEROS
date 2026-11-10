using System;
using System.Data;

namespace AspxMvc.Models
{
    public sealed class HistorialIngresosViewModel
    {
        public const int FilasPorPagina = 25;

        public DateTime Mes { get; internal set; }
        public DateTime MesActual { get; internal set; }
        public decimal Total { get; internal set; }
        public int Cantidad { get; internal set; }
        public int Pagina { get; internal set; }
        public int Paginas => Cantidad == 0 ? 1 : (Cantidad - 1) / FilasPorPagina + 1;
        public DataTable Movimientos { get; internal set; }
    }
}
