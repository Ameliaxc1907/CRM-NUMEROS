import pyodbc

connString = 'Driver={SQL Server};Server=68.178.204.190;Database=db_aab800_numerosacesores;Uid=numericasoft;Pwd=numericaecuador;'
try:
    conn = pyodbc.connect(connString)
    cursor = conn.cursor()
    
    try:
        cursor.execute("ALTER TABLE ServicioClienteSeguimiento ADD CONSTRAINT DF_ServicioClienteSeguimiento_FechaCreacion DEFAULT GETDATE() FOR FechaCreacion")
        print("Added DF_ServicioClienteSeguimiento_FechaCreacion")
    except Exception as e:
        print(e)
        
    try:
        cursor.execute("ALTER TABLE ServicioClienteSeguimiento ADD CONSTRAINT DF_ServicioClienteSeguimiento_FechaActualizacion DEFAULT GETDATE() FOR FechaActualizacion")
        print("Added DF_ServicioClienteSeguimiento_FechaActualizacion")
    except Exception as e:
        print(e)

    try:
        cursor.execute("ALTER TABLE ServicioClienteSeguimientoDetalle ADD CONSTRAINT DF_ServicioClienteSeguimientoDetalle_FechaRegistro DEFAULT GETDATE() FOR FechaRegistro")
        print("Added DF_ServicioClienteSeguimientoDetalle_FechaRegistro")
    except Exception as e:
        print(e)

    cursor.execute("UPDATE ServicioClienteSeguimiento SET FechaCreacion = GETDATE() WHERE FechaCreacion IS NULL")
    cursor.execute("UPDATE ServicioClienteSeguimiento SET FechaActualizacion = GETDATE() WHERE FechaActualizacion IS NULL")
    cursor.execute("UPDATE ServicioClienteSeguimientoDetalle SET FechaRegistro = GETDATE() WHERE FechaRegistro IS NULL")
    
    conn.commit()
    print("Dates updated!")
except Exception as e:
    print(e)