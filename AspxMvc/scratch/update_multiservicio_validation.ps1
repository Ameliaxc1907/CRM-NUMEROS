$path = 'c:\Users\ameli\source\repos\CRM\AspxMvc\GestionTributaria\GTVENTAS.MultiServicio.cs'
$lines = [System.IO.File]::ReadAllLines($path, [System.Text.Encoding]::UTF8)
$newLines = New-Object System.Collections.Generic.List[string]

for ($i = 0; $i -lt $lines.Length; $i++) {
    $line = $lines[$i]
    $newLines.Add($line)

    # In CapturarServicioActual: after validarVenta
    if ($line.Contains('if (validarFormulario && !validarVenta(0, false, preanalisisDevolucion))')) {
        $newLines.Add('            if (EsModoDevoluciones() && validarFormulario)')
        $newLines.Add('            {')
        $newLines.Add('                decimal estimadoVal = v.validaNum(txtValorSaldoFavorEstimado.Text);')
        $newLines.Add('                if (estimadoVal <= 0)')
        $newLines.Add('                {')
        $newLines.Add('                    mostrarMensaje("EL VALOR DEL SALDO A FAVOR ESTIMADO (CASILLA 869) DEBE SER MAYOR A CERO");')
        $newLines.Add('                    return false;')
        $newLines.Add('                }')
        $newLines.Add('            }')
    }

    # In GuardarLoteServicios: after grupo tercera edad catch block
    if ($line.Contains('NO SE PUDO VALIDAR EL GRUPO DE TERCERA EDAD') -and $lines[$i+2].Trim() -eq '}') {
        $newLines.Add($lines[$i+1])
        $newLines.Add($lines[$i+2])
        $i += 2
        $newLines.Add('            if (EsModoDevoluciones())')
        $newLines.Add('            {')
        $newLines.Add('                foreach (var sItem in servicios)')
        $newLines.Add('                {')
        $newLines.Add('                    if (!GestionTributaria.OrdenesDevolucionesService.EsServicioRentaPorDescripcion(sItem.Servicio))')
        $newLines.Add('                    {')
        $newLines.Add('                        mostrarMensaje("EL SERVICIO SELECCIONADO NO CORRESPONDE A UN SERVICIO AUTORIZADO DE DEVOLUCION DE RENTA");')
        $newLines.Add('                        return;')
        $newLines.Add('                    }')
        $newLines.Add('                    if (sItem.ValorSaldoFavorEstimado == null || sItem.ValorSaldoFavorEstimado.Value <= 0)')
        $newLines.Add('                    {')
        $newLines.Add('                        mostrarMensaje("EL VALOR DEL SALDO A FAVOR ESTIMADO (CASILLA 869) DEBE SER MAYOR A CERO");')
        $newLines.Add('                        return;')
        $newLines.Add('                    }')
        $newLines.Add('                    try')
        $newLines.Add('                    {')
        $newLines.Add('                        GestionTributaria.OrdenesDevolucionesService.ValidarOrdenNoDuplicada(sItem.IdCliente, sItem.IdServicio, sItem.Anio);')
        $newLines.Add('                    }')
        $newLines.Add('                    catch (InvalidOperationException ex)')
        $newLines.Add('                    {')
        $newLines.Add('                        mostrarMensaje(ex.Message.ToUpperInvariant());')
        $newLines.Add('                        return;')
        $newLines.Add('                    }')
        $newLines.Add('                    catch (SqlException ex) when (ex.Number == 51301)')
        $newLines.Add('                    {')
        $newLines.Add('                        mostrarMensaje("OPERACION RECHAZADA: YA EXISTE UNA ORDEN ACTIVA PARA ESTE CLIENTE, SERVICIO Y EJERCICIO FISCAL.");')
        $newLines.Add('                        return;')
        $newLines.Add('                    }')
        $newLines.Add('                }')
        $newLines.Add('            }')
    }
}

[System.IO.File]::WriteAllLines($path, $newLines.ToArray(), [System.Text.Encoding]::UTF8)
Write-Output "GTVENTAS.MultiServicio.cs validation successfully added."
