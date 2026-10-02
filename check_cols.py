import pyodbc
conn = pyodbc.connect('Driver={SQL Server};Server=localhost\SQLEXPRESS;Database=DB_9AE444_facturacionAv;Trusted_Connection=yes;')
cursor = conn.cursor()
cursor.execute("SELECT COLUMN_NAME, DATA_TYPE FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'CRM_COMUNICACIONES'")
for row in cursor:
    print(row.COLUMN_NAME, row.DATA_TYPE)