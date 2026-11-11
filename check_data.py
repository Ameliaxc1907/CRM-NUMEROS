import pyodbc

conn_str = 'DRIVER={ODBC Driver 17 for SQL Server};SERVER=68.178.204.190;DATABASE=db_aab800_numerosacesores;UID=numericasoft;PWD=numericaecuador;'
conn = pyodbc.connect(conn_str)
cur = conn.cursor()
cur.execute("SELECT codigo, cuenta, nivel FROM CONTPLANCUENTAS WHERE codigo LIKE '1.1.1%' ORDER BY codigo")
for r in cur.fetchall():
    print(r)
conn.close()
