import pyodbc

connString = 'Driver={SQL Server};Server=68.178.204.190;Database=db_aab800_numerosacesores;Uid=numericasoft;Pwd=numericaecuador;'
try:
    conn = pyodbc.connect(connString)
    cursor = conn.cursor()
    cursor.execute('''
    SELECT
        KCU.CONSTRAINT_NAME,
        KCU.COLUMN_NAME,
        KCU.TABLE_NAME
    FROM INFORMATION_SCHEMA.KEY_COLUMN_USAGE KCU
    JOIN INFORMATION_SCHEMA.TABLE_CONSTRAINTS TC
        ON KCU.CONSTRAINT_NAME = TC.CONSTRAINT_NAME
    WHERE TC.CONSTRAINT_TYPE = 'FOREIGN KEY'
    AND KCU.TABLE_NAME = 'ServicioClienteInteracciones'
    ''')
    rows = cursor.fetchall()
    print(rows)
except Exception as e:
    print(e)