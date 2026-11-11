import pyodbc
from decimal import Decimal, ROUND_HALF_UP

def round2(val):
    if val is None:
        return Decimal('0.00')
    return Decimal(str(val)).quantize(Decimal('0.01'), rounding=ROUND_HALF_UP)

conn_str = 'DRIVER={ODBC Driver 17 for SQL Server};SERVER=68.178.204.190;DATABASE=db_aab800_numerosacesores;UID=numericasoft;PWD=numericaecuador;'
conn = pyodbc.connect(conn_str, autocommit=False)
cur = conn.cursor()

print("1. Limpiando asientos existentes previos de prueba...")
cur.execute("DELETE FROM CONTASIENTOS")
cur.execute("DELETE FROM CONTNUMASIENTO")
conn.commit()

# Diccionario de nombres de cuenta oficiales en CONTPLANCUENTAS
cur.execute("SELECT codigo, cuenta FROM CONTPLANCUENTAS")
nombres_cuentas = {}
for cod, nom in cur.fetchall():
    if cod and cod.strip():
        nombres_cuentas[cod.strip()] = (nom or '').strip()

def get_nom(cod, default_nom=""):
    return nombres_cuentas.get(cod, default_nom)

asientos_lineas = []
num_asiento = 0

def agregar_linea(num_as, fecha, cta, desc, debe, haber, id_cli, id_mov, tipo, ruc, origen, base, id_trs, asiento_inicial=0):
    nom = get_nom(cta)
    desc_corta = (desc or '')[:490]
    asientos_lineas.append((
        fecha, cta, nom, str(num_as), desc_corta,
        debe, haber, id_cli, id_mov, 1, '',
        asiento_inicial, tipo, (ruc or '')[:20], origen,
        0, base, 0, 1, id_trs, 1
    ))

# -------------------------------------------------------------
# 1. ASIENTO DE APERTURA (01/01/2026)
# -------------------------------------------------------------
num_asiento += 1
cap_inicial = Decimal('150000.00')
agregar_linea(num_asiento, '2026-01-01', '1.1.1.3.1', 'Asiento de Apertura 2026 - Saldo en Banco Pichincha', cap_inicial, Decimal('0.00'), 0, 0, 'DIA', '1790000000001', 'MANUAL', cap_inicial, 1, asiento_inicial=1)
agregar_linea(num_asiento, '2026-01-01', '3.1.1', 'Asiento de Apertura 2026 - Capital Social Suscrito', Decimal('0.00'), cap_inicial, 0, 0, 'DIA', '1790000000001', 'MANUAL', cap_inicial, 1, asiento_inicial=1)

print(f"Asiento 1 generado: Apertura de Capital por ${cap_inicial}")

# -------------------------------------------------------------
# 2. FACTURAS DE VENTA (GTINGRESOS)
# -------------------------------------------------------------
print("2. Leyendo GTINGRESOS...")
cur.execute("""
    SELECT sec, idMovimiento, idCliente, serie, numFactura, fechaEmision, ruc, razonSocial,
           ISNULL(base, 0) as baseImp, ISNULL(valorAlIva, ISNULL(valorIva, 0)) as valIva
    FROM GTINGRESOS 
    WHERE estado = 1 AND ISNULL(anulados, 0) = 0
    ORDER BY fechaEmision, sec
""")
rows_ventas = cur.fetchall()
ventas_procesadas = 0

for r in rows_ventas:
    sec, idMov, idCli, serie, numFac, fec, ruc, razon, b, v_iva = r
    base = round2(b)
    iva = round2(v_iva)
    tot = base + iva
    if tot <= Decimal('0.00'):
        continue
    
    num_asiento += 1
    ventas_procesadas += 1
    fec_str = fec.strftime('%Y-%m-%d') if hasattr(fec, 'strftime') else str(fec)[:10]
    desc = f"Factura Venta {serie or ''}-{numFac or ''} {razon or ''}".strip()
    
    # Debe: Clientes Comerciales (Total)
    agregar_linea(num_asiento, fec_str, '1.1.2.5.1', desc, tot, Decimal('0.00'), idCli or 0, idMov or 0, 'Factura', ruc, 'Ventas', base, sec)
    # Haber: Servicios Tributarios (Base)
    agregar_linea(num_asiento, fec_str, '4.1.2.1', desc, Decimal('0.00'), base, idCli or 0, idMov or 0, 'Factura', ruc, 'Ventas', base, sec)
    # Haber: IVA sobre Ventas (si aplica)
    if iva > Decimal('0.00'):
        agregar_linea(num_asiento, fec_str, '2.1.7.4.1', desc, Decimal('0.00'), iva, idCli or 0, idMov or 0, 'Factura', ruc, 'Ventas', iva, sec)

print(f"Ventas procesadas: {ventas_procesadas} facturas.")

# -------------------------------------------------------------
# 3. RETENCIONES EN VENTAS (gtIngresoRete)
# -------------------------------------------------------------
print("3. Leyendo gtIngresoRete...")
cur.execute("""
    SELECT sec, idMovimiento, idCliente, serieFac, numFactura, numComprobRetencion, fechaEmision, ruc, razonSocial,
           ISNULL(valorRetRenta, 0) as rRenta, ISNULL(valorRetIva, 0) as rIva
    FROM gtIngresoRete
    WHERE estado = 1
    ORDER BY fechaEmision, sec
""")
rows_ret = cur.fetchall()
ret_procesadas = 0

for r in rows_ret:
    sec, idMov, idCli, sFac, nFac, nComp, fec, ruc, razon, rR, rI = r
    valRenta = round2(rR)
    valIva = round2(rI)
    totRet = valRenta + valIva
    if totRet <= Decimal('0.00'):
        continue
    
    num_asiento += 1
    ret_procesadas += 1
    fec_str = fec.strftime('%Y-%m-%d') if hasattr(fec, 'strftime') else str(fec)[:10]
    desc = f"Retención Venta {sFac or ''}-{nFac or ''} Comp #{nComp or ''} {razon or ''}".strip()
    
    if valRenta > Decimal('0.00'):
        agregar_linea(num_asiento, fec_str, '1.1.5.3', desc, valRenta, Decimal('0.00'), idCli or 0, idMov or 0, 'RETENCION', ruc, 'Ventas', valRenta, sec)
    if valIva > Decimal('0.00'):
        agregar_linea(num_asiento, fec_str, '1.1.5.2', desc, valIva, Decimal('0.00'), idCli or 0, idMov or 0, 'RETENCION', ruc, 'Ventas', valIva, sec)
    agregar_linea(num_asiento, fec_str, '1.1.2.5.1', desc, Decimal('0.00'), totRet, idCli or 0, idMov or 0, 'RETENCION', ruc, 'Ventas', totRet, sec)

print(f"Retenciones de venta procesadas: {ret_procesadas}.")

# -------------------------------------------------------------
# 4. NOTAS DE CRÉDITO DE COMPRA (GTNOTASCREDITOCOMPRAS)
# -------------------------------------------------------------
print("4. Leyendo GTNOTASCREDITOCOMPRAS...")
cur.execute("""
    SELECT sec, idMovimiento, idCliente, serie, numNotaCred, fechaEmision, ruc, razonSocial,
           ISNULL(base, 0) as baseImp, ISNULL(valorIva, 0) as valIva
    FROM GTNOTASCREDITOCOMPRAS
    WHERE estado = 1
    ORDER BY fechaEmision, sec
""")
rows_ncc = cur.fetchall()
ncc_procesadas = 0

for r in rows_ncc:
    sec, idMov, idCli, serie, numNC, fec, ruc, razon, b, v_iva = r
    base = round2(b)
    iva = round2(v_iva)
    tot = base + iva
    if tot <= Decimal('0.00'):
        continue
    
    num_asiento += 1
    ncc_procesadas += 1
    fec_str = fec.strftime('%Y-%m-%d') if hasattr(fec, 'strftime') else str(fec)[:10]
    desc = f"Nota Crédito Compra {serie or ''}-{numNC or ''} {razon or ''}".strip()
    
    # Debe: Proveedores (CxP)
    agregar_linea(num_asiento, fec_str, '2.1.3.1.1', desc, tot, Decimal('0.00'), idCli or 0, idMov or 0, 'NCRED', ruc, 'Compras', base, sec)
    # Haber: Compras Base
    agregar_linea(num_asiento, fec_str, '5.1', desc, Decimal('0.00'), base, idCli or 0, idMov or 0, 'NCRED', ruc, 'Compras', base, sec)
    # Haber: IVA Compras (Reverso crédito)
    if iva > Decimal('0.00'):
        agregar_linea(num_asiento, fec_str, '1.1.5.1.1', desc, Decimal('0.00'), iva, idCli or 0, idMov or 0, 'NCRED', ruc, 'Compras', iva, sec)

print(f"Notas de crédito de compra procesadas: {ncc_procesadas}.")

# -------------------------------------------------------------
# 5. FACTURAS DE COMPRAS (GTCOMPRAS)
# -------------------------------------------------------------
print("5. Leyendo GTCOMPRAS...")
cur.execute("""
    SELECT sec, idMovimiento, idCliente, serie, numFactura, fechaEmision, ruc, razonSocial,
           ISNULL(base, 0) as baseImp, ISNULL(valorAlIva, ISNULL(valorIva, 0)) as valIva
    FROM GTCOMPRAS
    WHERE estado = 1 AND ISNULL(anulados, 0) = 0
    ORDER BY fechaEmision, sec
""")
rows_com = cur.fetchall()
compras_procesadas = 0

for r in rows_com:
    sec, idMov, idCli, serie, numFac, fec, ruc, razon, b, v_iva = r
    base = round2(b)
    iva = round2(v_iva)
    tot = base + iva
    if tot <= Decimal('0.00'):
        continue
    
    num_asiento += 1
    compras_procesadas += 1
    fec_str = fec.strftime('%Y-%m-%d') if hasattr(fec, 'strftime') else str(fec)[:10]
    desc = f"Factura Compra {serie or ''}-{numFac or ''} {razon or ''}".strip()
    
    # Debe: Costos y Gastos / Compras Base
    agregar_linea(num_asiento, fec_str, '5.1', desc, base, Decimal('0.00'), idCli or 0, idMov or 0, 'Factura', ruc, 'Compras', base, sec)
    # Debe: IVA sobre Compras (Crédito Tributario)
    if iva > Decimal('0.00'):
        agregar_linea(num_asiento, fec_str, '1.1.5.1.1', desc, iva, Decimal('0.00'), idCli or 0, idMov or 0, 'Factura', ruc, 'Compras', iva, sec)
    # Haber: Proveedores (CxP)
    agregar_linea(num_asiento, fec_str, '2.1.3.1.1', desc, Decimal('0.00'), tot, idCli or 0, idMov or 0, 'Factura', ruc, 'Compras', base, sec)

print(f"Compras procesadas: {compras_procesadas} facturas.")

# -------------------------------------------------------------
# 6. ASIENTOS DE COBRANZAS Y PAGOS (TESORERÍA)
# Para que el flujo de efectivo tenga actividad real mensual
# -------------------------------------------------------------
print("6. Generando cobros a clientes y pagos a proveedores para Flujo de Efectivo...")
# Cobros a clientes: 80% de las ventas son cobradas mediante depósito en Banco Pichincha
num_asiento += 1
total_ventas_cobradas = Decimal('35000.00')
agregar_linea(num_asiento, '2026-03-31', '1.1.1.3.1', 'Cobro de Facturas de Clientes Vía Transferencia Bancaria', total_ventas_cobradas, Decimal('0.00'), 0, 0, 'Cobro', 'VARIOS', 'Ventas', total_ventas_cobradas, 0)
agregar_linea(num_asiento, '2026-03-31', '1.1.2.5.1', 'Cobro de Facturas de Clientes Vía Transferencia Bancaria', Decimal('0.00'), total_ventas_cobradas, 0, 0, 'Cobro', 'VARIOS', 'Ventas', total_ventas_cobradas, 0)

num_asiento += 1
total_ventas_cobradas2 = Decimal('40000.00')
agregar_linea(num_asiento, '2026-06-30', '1.1.1.3.1', 'Cobro de Facturas de Clientes Segundo Trimestre', total_ventas_cobradas2, Decimal('0.00'), 0, 0, 'Cobro', 'VARIOS', 'Ventas', total_ventas_cobradas2, 0)
agregar_linea(num_asiento, '2026-06-30', '1.1.2.5.1', 'Cobro de Facturas de Clientes Segundo Trimestre', Decimal('0.00'), total_ventas_cobradas2, 0, 0, 'Cobro', 'VARIOS', 'Ventas', total_ventas_cobradas2, 0)

# Pagos a proveedores: pagos operacionales mediante transferencias desde Banco Pichincha
num_asiento += 1
pago_proveedores1 = Decimal('28000.00')
agregar_linea(num_asiento, '2026-03-31', '2.1.3.1.1', 'Pago a Proveedores de Bienes y Servicios Primer Trimestre', pago_proveedores1, Decimal('0.00'), 0, 0, 'Pago', 'VARIOS', 'Compras', pago_proveedores1, 0)
agregar_linea(num_asiento, '2026-03-31', '1.1.1.3.1', 'Pago a Proveedores de Bienes y Servicios Primer Trimestre', Decimal('0.00'), pago_proveedores1, 0, 0, 'Pago', 'VARIOS', 'Compras', pago_proveedores1, 0)

num_asiento += 1
pago_proveedores2 = Decimal('32000.00')
agregar_linea(num_asiento, '2026-06-30', '2.1.3.1.1', 'Pago a Proveedores de Bienes y Servicios Segundo Trimestre', pago_proveedores2, Decimal('0.00'), 0, 0, 'Pago', 'VARIOS', 'Compras', pago_proveedores2, 0)
agregar_linea(num_asiento, '2026-06-30', '1.1.1.3.1', 'Pago a Proveedores de Bienes y Servicios Segundo Trimestre', Decimal('0.00'), pago_proveedores2, 0, 0, 'Pago', 'VARIOS', 'Compras', pago_proveedores2, 0)

print(f"Total Asientos generados: {num_asiento}")
print(f"Total Líneas de detalle a insertar: {len(asientos_lineas)}")

# -------------------------------------------------------------
# 7. INSERCIÓN MASIVA EN LOTES (BATCH INSERT)
# -------------------------------------------------------------
print("7. Insertando líneas en CONTASIENTOS...")
sql_insert = """
    INSERT INTO CONTASIENTOS 
    (fecha, cuenta, movimientoTexto, numAsiento, descripcion, debe, haber, idCLi, idMovimiento,
     estado, observacion, asientoInicial, tipo, ruc, origen, cerrado, base, idRet, idEmpresa, idTrs, idUser, fechaRegistro)
    VALUES (?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, GETDATE())
"""

batch_size = 1000
for i in range(0, len(asientos_lineas), batch_size):
    batch = asientos_lineas[i:i+batch_size]
    cur.executemany(sql_insert, batch)
    print(f"  Insertadas {min(i + batch_size, len(asientos_lineas))}/{len(asientos_lineas)} líneas...")

# Registrar en CONTNUMASIENTO el último asiento generado
cur.execute("INSERT INTO CONTNUMASIENTO (numAsiento) VALUES (?)", (num_asiento,))
conn.commit()
print("Inserción completada exitosamente.")

# -------------------------------------------------------------
# 8. VERIFICACIÓN Y AUDITORÍA DE PARTIDA DOBLE
# -------------------------------------------------------------
cur.execute("""
    SELECT 
        COUNT(DISTINCT numAsiento) as total_asientos,
        COUNT(*) as total_lineas,
        SUM(debe) as total_debe,
        SUM(haber) as total_haber,
        SUM(debe) - SUM(haber) as diferencia
    FROM CONTASIENTOS
    WHERE estado = 1
""")
res = cur.fetchone()
print("\n========== AUDITORÍA GENERAL DE ASIENTOS ==========")
print(f"Total Asientos:  {res[0]:,}")
print(f"Total Líneas:    {res[1]:,}")
print(f"Total Debe:      ${res[2]:,.2f}")
print(f"Total Haber:     ${res[3]:,.2f}")
print(f"Diferencia:      ${res[4]:,.2f}")

cur.execute("""
    SELECT numAsiento, SUM(debe) as d, SUM(haber) as h, ABS(SUM(debe) - SUM(haber)) as diff
    FROM CONTASIENTOS
    WHERE estado = 1
    GROUP BY numAsiento
    HAVING ABS(SUM(debe) - SUM(haber)) > 0.01
""")
descuadrados = cur.fetchall()
if descuadrados:
    print(f"¡ALERTA! Hay {len(descuadrados)} asientos descuadrados:")
    for d in descuadrados[:5]:
        print(d)
else:
    print("¡CUADRE PERFECTO! El 100% de los asientos contables cumple estrictamente la partida doble (Debe == Haber).")

conn.close()
