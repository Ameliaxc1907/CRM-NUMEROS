import pyodbc

connString = 'Driver={SQL Server};Server=68.178.204.190;Database=db_aab800_numerosacesores;Uid=numericasoft;Pwd=numericaecuador;'
try:
    conn = pyodbc.connect(connString)
    cursor = conn.cursor()
    cursor.execute("DELETE FROM ServicioClienteInteracciones WHERE Id = 1")
    conn.commit()
    print("Deleted dummy record")
except Exception as e:
    print(e)