import pyodbc

conn_str = 'Driver={SQL Server};Server=68.178.204.190;Database=db_aab800_numerosacesores;UID=numericasoft;PWD=numericaecuador;'
try:
    conn = pyodbc.connect(conn_str)
    cursor = conn.cursor()
    cursor.execute("SELECT COLUMN_NAME FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'ServicioClienteInteracciones'")
    columns = [row[0] for row in cursor.fetchall()]
    print('ServicioClienteInteracciones columns:', columns)
except Exception as e:
    print('Error connecting to DB:', str(e))