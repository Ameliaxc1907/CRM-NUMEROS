import pyodbc

connString = 'Driver={SQL Server};Server=68.178.204.190;Database=db_aab800_numerosacesores;Uid=numericasoft;Pwd=numericaecuador;'
try:
    conn = pyodbc.connect(connString)
    cursor = conn.cursor()
    cursor.execute("INSERT INTO ServicioClienteInteracciones (IdSeguimiento, IdUsuario, TipoInteraccion, Destinatario, Asunto, Mensaje, EstadoEnvio, ArchivosAdjuntos) VALUES (2, 2, 'NOTA', null, 'Nota Interna', 'Prueba', 'COMPLETADO', null)")
    conn.commit()
    print("Success")
except Exception as e:
    print(e)