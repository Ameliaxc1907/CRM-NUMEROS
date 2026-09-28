import pyodbc

connString = 'Driver={SQL Server};Server=68.178.204.190;Database=db_aab800_numerosacesores;Uid=numericasoft;Pwd=numericaecuador;'
try:
    conn = pyodbc.connect(connString)
    cursor = conn.cursor()
    cursor.execute("ALTER TABLE ServicioClienteSeguimientoActividad ADD CONSTRAINT DF_ServicioClienteSeguimientoActividad_FechaActividad DEFAULT GETDATE() FOR FechaActividad")
    cursor.execute("UPDATE ServicioClienteSeguimientoActividad SET FechaActividad = GETDATE() WHERE FechaActividad IS NULL")
    conn.commit()
    print("Default constraints added and rows updated!")
except Exception as e:
    print(e)