import pyodbc

connString = 'Driver={SQL Server};Server=68.178.204.190;Database=db_aab800_numerosacesores;Uid=numericasoft;Pwd=numericaecuador;'
try:
    conn = pyodbc.connect(connString)
    cursor = conn.cursor()
    cursor.execute("ALTER TABLE ServicioClienteSeguimientoHistorial ADD CONSTRAINT DF_ServicioClienteSeguimientoHistorial_FechaCambio DEFAULT GETDATE() FOR FechaCambio")
    cursor.execute("UPDATE ServicioClienteSeguimiento SET FechaCreacion = GETDATE() WHERE FechaCreacion IS NULL")
    cursor.execute("UPDATE ServicioClienteSeguimiento SET FechaActualizacion = GETDATE() WHERE FechaActualizacion IS NULL")
    cursor.execute("UPDATE ServicioClienteSeguimientoHistorial SET FechaCambio = GETDATE() WHERE FechaCambio IS NULL")
    conn.commit()
    print("Default constraints added and rows updated!")
except Exception as e:
    print(e)