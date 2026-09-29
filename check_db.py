import sqlite3
import pyodbc

connString = 'Driver={SQL Server};Server=68.178.204.190;Database=db_aab800_numerosacesores;Uid=numericasoft;Pwd=numericaecuador;'
try:
    conn = pyodbc.connect(connString)
    cursor = conn.cursor()
    cursor.execute("SELECT TOP 5 Id, IdSeguimiento, TipoInteraccion, Mensaje FROM ServicioClienteInteracciones ORDER BY FechaRegistro DESC")
    rows = cursor.fetchall()
    print("SERVICIOCLIENTEINTERACCIONES:")
    for row in rows:
        print(row)
        
    cursor.execute("SELECT TOP 5 Id, IdOportunidad, TipoInteraccion, Mensaje FROM GTCrmInteracciones ORDER BY FechaRegistro DESC")
    rows2 = cursor.fetchall()
    print("\nGTCRMINTERACCIONES:")
    for row in rows2:
        print(row)
        
except Exception as e:
    print(e)