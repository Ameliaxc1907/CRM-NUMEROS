import pyodbc

connString = 'Driver={SQL Server};Server=68.178.204.190;Database=db_aab800_numerosacesores;Uid=numericasoft;Pwd=numericaecuador;'
try:
    conn = pyodbc.connect(connString)
    cursor = conn.cursor()
    cursor.execute("ALTER TABLE ServicioClienteSeguimiento ADD CONSTRAINT DF_ServicioClienteSeguimiento_Estado DEFAULT 'ACTIVA' FOR Estado")
    cursor.execute("UPDATE ServicioClienteSeguimiento SET Estado = 'ACTIVA' WHERE Estado IS NULL")
    conn.commit()
    print("Estado default added and rows updated!")
except Exception as e:
    print(e)