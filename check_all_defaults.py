import pyodbc

connString = 'Driver={SQL Server};Server=68.178.204.190;Database=db_aab800_numerosacesores;Uid=numericasoft;Pwd=numericaecuador;'
try:
    conn = pyodbc.connect(connString)
    cursor = conn.cursor()
    cursor.execute('''
    SELECT t.name as table_name, c.name as column_name, d.definition
    FROM sys.columns c
    JOIN sys.tables t ON c.object_id = t.object_id
    LEFT JOIN sys.default_constraints d ON c.default_object_id = d.object_id
    WHERE t.name IN ('ServicioClienteSeguimiento', 'ServicioClienteSeguimientoActividad')
    AND c.name LIKE '%Fecha%'
    ''')
    rows = cursor.fetchall()
    for row in rows:
        print(row)
except Exception as e:
    print(e)