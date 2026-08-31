using ApiTramites.Models;
using ClosedXML.Excel;

namespace ApiTramites.Services;

public sealed class ExcelService
{
    private const string HojaOrigen = "Hoja1";
    private const string HojaEstados = "Estados SRI";

    public List<ClienteTramite> LeerOCrear(string ruta)
    {
        if (!File.Exists(ruta))
            throw new FileNotFoundException($"No se encontró el archivo Excel de trámites: {ruta}");

        using var libro = new XLWorkbook(ruta);
        var ws = libro.Worksheet(HojaOrigen);
        var ultimaFila = ws.LastRowUsed()?.RowNumber() ?? 0;

        var estadosPrevios = LeerEstadosPrevios(libro);
        var resultado = new List<ClienteTramite>();

        // Columnas relevantes del Excel real:
        // A Proceso, B Nombre, C Tipo de trámite, D Detalle, F Etapa,
        // H Trámite No., I Providencia No., J Fecha límite.
        for (var fila = 1; fila <= ultimaFila; fila++)
        {
            var etapa = ws.Cell(fila, 6).GetString().Trim();
            var numero = ws.Cell(fila, 8).GetString().Trim();

            if (!etapa.Equals("SRI", StringComparison.OrdinalIgnoreCase)) continue;
            if (!EsNumeroTramiteValido(numero)) continue;

            estadosPrevios.TryGetValue(numero, out var previo);

            resultado.Add(new ClienteTramite
            {
                FilaOrigen = fila,
                Proceso = ws.Cell(fila, 1).GetString().Trim(),
                Cliente = ws.Cell(fila, 2).GetString().Trim(),
                TipoTramite = ws.Cell(fila, 3).GetString().Trim(),
                Detalle = ws.Cell(fila, 4).GetString().Trim(),
                NumeroTramite = numero,
                ProvidenciaNumero = !string.IsNullOrWhiteSpace(previo?.ProvidenciaNumero)
                    ? previo.ProvidenciaNumero
                    : ws.Cell(fila, 9).GetString().Trim(),
                FechaLimite = ws.Cell(fila, 10).TryGetValue<DateTime>(out var fechaLimite) ? fechaLimite : null,
                EstadoAnterior = previo?.EstadoAnterior ?? string.Empty,
                EstadoActual = previo?.EstadoActual ?? string.Empty,
                EstadoSri = previo?.EstadoSri ?? string.Empty,
                FechaConsulta = previo?.FechaConsulta,
                Cambio = previo?.Cambio ?? false,
                ActivoConsulta = previo?.ActivoConsulta ?? true,
                RequiereGestionManual = previo?.RequiereGestionManual ?? false,
                ProvidenciaDescargada = previo?.ProvidenciaDescargada ?? false,
                RutaProvidenciaPdf = previo?.RutaProvidenciaPdf ?? string.Empty,
                FechaNotificacionProvidencia = previo?.FechaNotificacionProvidencia,
                Error = previo?.Error ?? string.Empty
            });
        }

        return resultado;
    }

    public void Guardar(string ruta, IReadOnlyList<ClienteTramite> tramites)
    {
        using var libro = new XLWorkbook(ruta);

        var existente = libro.Worksheets.FirstOrDefault(x => x.Name == HojaEstados);
        existente?.Delete();

        var ws = libro.AddWorksheet(HojaEstados);
        var encabezados = new[]
        {
            "FilaOrigen", "Proceso", "Cliente", "TipoTramite", "Detalle", "NumeroTramite",
            "ProvidenciaNumero", "FechaLimite", "EstadoAnterior", "EstadoActual", "EstadoSri",
            "FechaConsulta", "Cambio", "ActivoConsulta", "RequiereGestionManual",
            "ProvidenciaDescargada", "RutaProvidenciaPdf", "FechaNotificacionProvidencia", "Error"
        };

        for (var i = 0; i < encabezados.Length; i++)
            ws.Cell(1, i + 1).Value = encabezados[i];

        for (var i = 0; i < tramites.Count; i++)
        {
            var t = tramites[i];
            var fila = i + 2;

            ws.Cell(fila, 1).Value = t.FilaOrigen;
            ws.Cell(fila, 2).Value = t.Proceso;
            ws.Cell(fila, 3).Value = t.Cliente;
            ws.Cell(fila, 4).Value = t.TipoTramite;
            ws.Cell(fila, 5).Value = t.Detalle;
            ws.Cell(fila, 6).Value = t.NumeroTramite;
            ws.Cell(fila, 7).Value = t.ProvidenciaNumero;
            if (t.FechaLimite.HasValue) ws.Cell(fila, 8).Value = t.FechaLimite.Value;
            ws.Cell(fila, 9).Value = t.EstadoAnterior;
            ws.Cell(fila, 10).Value = t.EstadoActual;
            ws.Cell(fila, 11).Value = t.EstadoSri;
            if (t.FechaConsulta.HasValue) ws.Cell(fila, 12).Value = t.FechaConsulta.Value;
            ws.Cell(fila, 13).Value = t.Cambio;
            ws.Cell(fila, 14).Value = t.ActivoConsulta;
            ws.Cell(fila, 15).Value = t.RequiereGestionManual;
            ws.Cell(fila, 16).Value = t.ProvidenciaDescargada;
            ws.Cell(fila, 17).Value = t.RutaProvidenciaPdf;
            if (t.FechaNotificacionProvidencia.HasValue) ws.Cell(fila, 18).Value = t.FechaNotificacionProvidencia.Value;
            ws.Cell(fila, 19).Value = t.Error;
        }

        ws.Row(1).Style.Font.Bold = true;
        ws.Row(1).Style.Fill.BackgroundColor = XLColor.FromHtml("#D9EAF7");
        ws.SheetView.FreezeRows(1);
        ws.Columns().AdjustToContents();
        ws.Column(5).Width = Math.Min(ws.Column(5).Width, 45);
        ws.Column(17).Width = Math.Min(ws.Column(17).Width, 65);
        ws.Column(19).Width = Math.Min(ws.Column(19).Width, 55);
        ws.Column(8).Style.DateFormat.Format = "dd/MM/yyyy";
        ws.Column(12).Style.DateFormat.Format = "dd/MM/yyyy HH:mm:ss";
        ws.Column(18).Style.DateFormat.Format = "dd/MM/yyyy HH:mm:ss";

        libro.Save();
    }

    private static bool EsNumeroTramiteValido(string numero)
    {
        return numero.Length == 16 && numero.All(char.IsDigit);
    }

    private static Dictionary<string, ClienteTramite> LeerEstadosPrevios(XLWorkbook libro)
    {
        var resultado = new Dictionary<string, ClienteTramite>(StringComparer.OrdinalIgnoreCase);
        var ws = libro.Worksheets.FirstOrDefault(x => x.Name == HojaEstados);
        if (ws is null) return resultado;

        var encabezados = ws.Row(1).CellsUsed()
            .ToDictionary(c => c.GetString().Trim(), c => c.Address.ColumnNumber, StringComparer.OrdinalIgnoreCase);

        int Col(string nombre, int fallback) => encabezados.TryGetValue(nombre, out var col) ? col : fallback;

        var ultimaFila = ws.LastRowUsed()?.RowNumber() ?? 1;
        for (var fila = 2; fila <= ultimaFila; fila++)
        {
            var numero = ws.Cell(fila, Col("NumeroTramite", 6)).GetString().Trim();
            if (string.IsNullOrWhiteSpace(numero)) continue;

            resultado[numero] = new ClienteTramite
            {
                NumeroTramite = numero,
                ProvidenciaNumero = ws.Cell(fila, Col("ProvidenciaNumero", 7)).GetString().Trim(),
                EstadoAnterior = ws.Cell(fila, Col("EstadoAnterior", 9)).GetString().Trim(),
                EstadoActual = ws.Cell(fila, Col("EstadoActual", 10)).GetString().Trim(),
                EstadoSri = ws.Cell(fila, Col("EstadoSri", 11)).GetString().Trim(),
                FechaConsulta = ws.Cell(fila, Col("FechaConsulta", 12)).TryGetValue<DateTime>(out var fecha) ? fecha : null,
                Cambio = ws.Cell(fila, Col("Cambio", 13)).TryGetValue<bool>(out var cambio) && cambio,
                ActivoConsulta = !ws.Cell(fila, Col("ActivoConsulta", 14)).TryGetValue<bool>(out var activo) || activo,
                RequiereGestionManual = ws.Cell(fila, Col("RequiereGestionManual", 15)).TryGetValue<bool>(out var manual) && manual,
                ProvidenciaDescargada = ws.Cell(fila, Col("ProvidenciaDescargada", 16)).TryGetValue<bool>(out var descargada) && descargada,
                RutaProvidenciaPdf = ws.Cell(fila, Col("RutaProvidenciaPdf", 17)).GetString().Trim(),
                FechaNotificacionProvidencia = ws.Cell(fila, Col("FechaNotificacionProvidencia", 18)).TryGetValue<DateTime>(out var fechaNotif) ? fechaNotif : null,
                Error = ws.Cell(fila, Col("Error", 19)).GetString().Trim()
            };
        }

        return resultado;
    }
}
