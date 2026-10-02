import pyodbc

conn_str = 'Driver={SQL Server};Server=68.178.204.190;Database=db_aab800_numerosacesores;UID=numericasoft;PWD=numericaecuador;'
try:
    conn = pyodbc.connect(conn_str)
    cursor = conn.cursor()
    cursor.execute("SELECT TOP 5 usu_nombre, email, usu_email FROM Usuario WHERE estado='A' OR usu_estado='A'")
    rows = cursor.fetchall()
    for r in rows:
        print(r)
except Exception as e:
    print('Error connecting to DB:', str(e))