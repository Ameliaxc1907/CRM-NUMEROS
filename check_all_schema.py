import pyodbc

connString = 'Driver={SQL Server};Server=68.178.204.190;Database=db_aab800_numerosacesores;Uid=numericasoft;Pwd=numericaecuador;'
try:
    conn = pyodbc.connect(connString)
    cursor = conn.cursor()
    cursor.execute('''
    SELECT c.name, d.definition
    FROM sys.columns c
    LEFT JOIN sys.default_constraints d ON c.default_object_id = d.object_id
    WHERE c.object_id IN (OBJECT_ID('ServicioClienteSeguimiento'), OBJECT_ID('ServicioClienteSeguimientoDetalle'))
    ''')
    rows = cursor.fetchall()
    for row in rows:
        print(row)
except Exception as e:
    print(e)