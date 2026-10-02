with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\CrmComunicaciones.cs', 'r', encoding='utf-8') as f:
    text = f.read()

import re

old_sql = '''                string sql = "" + (esServicioCliente ? "INSERT INTO ServicioClienteInteracciones (IdSeguimiento" : "" + (esServicioCliente ? "INSERT INTO ServicioClienteInteracciones (IdSeguimiento" : "INSERT INTO GTCrmInteracciones (IdOportunidad") + "") + ", IdUsuario, TipoInteraccion, Destinatario, Asunto, Mensaje, EstadoEnvio, ArchivosAdjuntos) VALUES (@op, @usu, @tipo, @dest, @asunto, @msg, @est, @adj)";'''

new_sql = '''                string sql = "";
                if (esServicioCliente)
                {
                    sql = "DECLARE @etapa VARCHAR(50); SELECT @etapa = Etapa FROM ServicioClienteSeguimiento WHERE Id = @op; INSERT INTO ServicioClienteInteracciones (IdSeguimiento, IdUsuario, TipoInteraccion, Destinatario, Asunto, Mensaje, EstadoEnvio, ArchivosAdjuntos, EstadoGeneral) VALUES (@op, @usu, @tipo, @dest, @asunto, @msg, @est, @adj, @etapa);";
                }
                else
                {
                    sql = "INSERT INTO GTCrmInteracciones (IdOportunidad, IdUsuario, TipoInteraccion, Destinatario, Asunto, Mensaje, EstadoEnvio, ArchivosAdjuntos) VALUES (@op, @usu, @tipo, @dest, @asunto, @msg, @est, @adj)";
                }'''

text = text.replace(old_sql, new_sql)

with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\CrmComunicaciones.cs', 'w', encoding='utf-8') as f:
    f.write(text)