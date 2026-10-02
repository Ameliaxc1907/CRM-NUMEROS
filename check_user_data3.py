import pyodbc

conn_str = 'Driver={SQL Server};Server=68.178.204.190;Database=db_aab800_numerosacesores;UID=numericasoft;PWD=numericaecuador;'
try:
    conn = pyodbc.connect(conn_str)
    cursor = conn.cursor()
    cursor.execute("SELECT usu_nombre, email, usu_email FROM Usuario WHERE email IS NOT NULL AND email <> '' OR usu_email IS NOT NULL AND usu_email <> ''")
    rows = cursor.fetchall()
    for r in rows:
        print(r)
except Exception as e:
    print('Error connecting to DB:', str(e))