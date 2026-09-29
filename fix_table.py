import pyodbc

connString = 'Driver={SQL Server};Server=68.178.204.190;Database=db_aab800_numerosacesores;Uid=numericasoft;Pwd=numericaecuador;'
try:
    conn = pyodbc.connect(connString)
    cursor = conn.cursor()
    cursor.execute("ALTER TABLE ServicioClienteInteracciones ADD CONSTRAINT DF_ServicioClienteInteracciones_FechaRegistro DEFAULT GETDATE() FOR FechaRegistro")
    cursor.execute("UPDATE ServicioClienteInteracciones SET FechaRegistro = GETDATE() WHERE FechaRegistro IS NULL")
    conn.commit()
    print("Default constraint added and rows updated!")
except Exception as e:
    print(e)