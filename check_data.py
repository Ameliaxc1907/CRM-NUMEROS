import pyodbc

connString = 'Driver={SQL Server};Server=68.178.204.190;Database=db_aab800_numerosacesores;Uid=numericasoft;Pwd=numericaecuador;'
try:
    conn = pyodbc.connect(connString)
    cursor = conn.cursor()
    cursor.execute("SELECT codCliente, nombreRazonSocial, correo, celular FROM CLIENTES WHERE nombreRazonSocial LIKE '%CERON%'")
    rows = cursor.fetchall()
    print("CLIENTES:")
    for row in rows:
        print(row)
        
    for row in rows:
        cod = row[0]
        print("\nGTEMAILPARAM for", cod)
        cursor.execute("SELECT descripcion, estado FROM GTEMAILPARAM WHERE idCliente = ?", cod)
        for r in cursor.fetchall():
            print(r)
        
        print("\nGTTELEFONOSPARAM for", cod)
        cursor.execute("SELECT descripcion, tipo, estado FROM GTTELEFONOSPARAM WHERE idCliente = ?", cod)
        for r in cursor.fetchall():
            print(r)
except Exception as e:
    print(e)