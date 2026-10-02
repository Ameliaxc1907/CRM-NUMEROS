import pyodbc

conn_str = 'Driver={SQL Server};Server=68.178.204.190;Database=db_aab800_numerosacesores;UID=numericasoft;PWD=numericaecuador;'
try:
    conn = pyodbc.connect(conn_str)
    cursor = conn.cursor()
    cursor.execute("IF COL_LENGTH('ServicioClienteInteracciones', 'EstadoGeneral') IS NULL ALTER TABLE ServicioClienteInteracciones ADD EstadoGeneral VARCHAR(50)")
    cursor.execute("UPDATE ServicioClienteInteracciones SET EstadoGeneral = (SELECT TOP 1 Etapa FROM ServicioClienteSeguimiento WHERE Id = ServicioClienteInteracciones.IdSeguimiento) WHERE EstadoGeneral IS NULL")
    conn.commit()
    print('Column EstadoGeneral added and populated.')
except Exception as e:
    print('Error:', str(e))