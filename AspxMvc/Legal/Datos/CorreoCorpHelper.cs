using System;
using System.Collections.Generic;
using System.Net.Mail;
using System.Security.Authentication;
using MailKit;
using MailKit.Net.Imap;
using MailKit.Net.Smtp;
using MailKit.Search;
using MailKit.Security;
using MimeKit;

namespace AspxMvc.Legal.Datos
{
    public sealed class CorreoImapMensajeDto
    {
        public string Uid;
        public string De;
        public string Asunto;
        public string Cuerpo;
        public DateTime FechaLocal;
    }

    public sealed class CorreoAdjuntoEmlDto
    {
        public string Nombre;
        public string ContentType;
        public byte[] Contenido;
    }

    public sealed class CorreoEmlDto
    {
        public string De;
        public string Asunto;
        public string Cuerpo;
        public DateTime? FechaLocal;
        public List<CorreoAdjuntoEmlDto> Adjuntos = new List<CorreoAdjuntoEmlDto>();
    }

    public static class CorreoCorpHelper
    {
        public static void ProbarCredenciales(string imapHost, int imapPort, string smtpHost, int smtpPort, string correo, string clave)
        {
            if (string.IsNullOrWhiteSpace(imapHost) || string.IsNullOrWhiteSpace(smtpHost))
                throw new InvalidOperationException("El servidor de correo corporativo no está configurado en Web.config.");

            using (var imap = new ImapClient())
            {
                imap.Timeout = 15000;
                imap.SslProtocols = SslProtocols.Tls12;
                var secImap = (imapPort == 143) ? SecureSocketOptions.StartTls : SecureSocketOptions.SslOnConnect;
                imap.Connect(imapHost, imapPort > 0 ? imapPort : 993, secImap);
                imap.Authenticate(correo, clave);
                imap.Disconnect(true);
            }

            using (var smtp = new MailKit.Net.Smtp.SmtpClient())
            {
                smtp.Timeout = 15000;
                smtp.SslProtocols = SslProtocols.Tls12;
                var secSmtp = (smtpPort == 587) ? SecureSocketOptions.StartTls : SecureSocketOptions.SslOnConnect;
                smtp.Connect(smtpHost, smtpPort > 0 ? smtpPort : 465, secSmtp);
                smtp.Authenticate(correo, clave);
                smtp.Disconnect(true);
            }
        }

        public static void ProbarImap(string imapHost, int imapPort, string correo, string clave)
        {
            if (string.IsNullOrWhiteSpace(imapHost))
                throw new InvalidOperationException("El servidor de correo corporativo no está configurado en Web.config.");

            using (var imap = new ImapClient())
            {
                imap.Timeout = 15000;
                imap.SslProtocols = SslProtocols.Tls12;
                var secImap = (imapPort == 143) ? SecureSocketOptions.StartTls : SecureSocketOptions.SslOnConnect;
                imap.Connect(imapHost, imapPort > 0 ? imapPort : 993, secImap);
                imap.Authenticate(correo, clave);
                imap.Disconnect(true);
            }
        }

        public static void EnviarSmtp(string smtpHost, int smtpPort, string correo, string clave, MailMessage mail)
        {
            var mime = MimeMessage.CreateFromMailMessage(mail);
            using (var smtp = new MailKit.Net.Smtp.SmtpClient())
            {
                smtp.Timeout = 20000;
                smtp.SslProtocols = SslProtocols.Tls12;
                var secOpt = (smtpPort == 587) ? SecureSocketOptions.StartTls : SecureSocketOptions.SslOnConnect;
                smtp.Connect(smtpHost, smtpPort > 0 ? smtpPort : 465, secOpt);
                smtp.Authenticate(correo, clave);
                smtp.Send(mime);
                smtp.Disconnect(true);
            }
        }

        public static byte[] ConstruirMimeRawBytes(MailMessage mail)
        {
            var mime = MimeMessage.CreateFromMailMessage(mail);
            using (var ms = new System.IO.MemoryStream())
            {
                mime.WriteTo(ms);
                return ms.ToArray();
            }
        }

        public static CorreoImapMensajeDto ParsearRawMime(byte[] rawBytes)
        {
            using (var ms = new System.IO.MemoryStream(rawBytes))
            {
                var mime = MimeMessage.Load(ms);
                string cue = !string.IsNullOrWhiteSpace(mime.TextBody) ? mime.TextBody : (mime.HtmlBody ?? "(Mensaje recibido)");
                return new CorreoImapMensajeDto
                {
                    Uid = mime.MessageId ?? "",
                    De = mime.From != null ? mime.From.ToString() : "",
                    Asunto = mime.Subject ?? "(Sin asunto)",
                    Cuerpo = cue,
                    FechaLocal = mime.Date != DateTimeOffset.MinValue ? mime.Date.UtcDateTime.AddHours(-5) : DateTime.UtcNow.AddHours(-5)
                };
            }
        }

        public static CorreoEmlDto ParsearEmlConAdjuntos(byte[] emlBytes)
        {
            using (var ms = new System.IO.MemoryStream(emlBytes))
            {
                var mime = MimeMessage.Load(ms);
                var dto = new CorreoEmlDto
                {
                    De = mime.From != null ? mime.From.ToString() : "",
                    Asunto = mime.Subject ?? "",
                    Cuerpo = !string.IsNullOrWhiteSpace(mime.TextBody) ? mime.TextBody : "",
                    FechaLocal = mime.Date != DateTimeOffset.MinValue ? (DateTime?)mime.Date.UtcDateTime.AddHours(-5) : null
                };
                foreach (var att in mime.Attachments)
                {
                    var part = att as MimePart;
                    if (part == null) continue;
                    using (var msA = new System.IO.MemoryStream())
                    {
                        part.Content.DecodeTo(msA);
                        dto.Adjuntos.Add(new CorreoAdjuntoEmlDto
                        {
                            Nombre = string.IsNullOrWhiteSpace(part.FileName) ? "adjunto.bin" : part.FileName,
                            ContentType = part.ContentType != null ? part.ContentType.MimeType : "application/octet-stream",
                            Contenido = msA.ToArray()
                        });
                    }
                }
                return dto;
            }
        }

        public static List<CorreoImapMensajeDto> BuscarPorAsuntoImap(string imapHost, int imapPort, string correo, string clave, string codigoExp, int maxMensajes = 10)
        {
            var res = new List<CorreoImapMensajeDto>();
            using (var imap = new ImapClient())
            {
                imap.Timeout = 20000;
                imap.SslProtocols = SslProtocols.Tls12;
                var secOpt = (imapPort == 143) ? SecureSocketOptions.StartTls : SecureSocketOptions.SslOnConnect;
                imap.Connect(imapHost, imapPort > 0 ? imapPort : 993, secOpt);
                imap.Authenticate(correo, clave);
                var inbox = imap.Inbox;
                inbox.Open(FolderAccess.ReadOnly);
                var uids = inbox.Search(SearchQuery.SubjectContains(codigoExp));
                int start = Math.Max(0, uids.Count - maxMensajes);
                for (int i = uids.Count - 1; i >= start; i--)
                {
                    var mime = inbox.GetMessage(uids[i]);
                    string msgId = !string.IsNullOrEmpty(mime.MessageId) ? mime.MessageId : uids[i].Id.ToString();
                    res.Add(new CorreoImapMensajeDto
                    {
                        Uid = "IMAP-" + msgId,
                        De = mime.From != null ? mime.From.ToString() : "",
                        Asunto = mime.Subject ?? "(Sin asunto)",
                        Cuerpo = !string.IsNullOrWhiteSpace(mime.TextBody) ? mime.TextBody : "(Mensaje recibido)",
                        FechaLocal = mime.Date != DateTimeOffset.MinValue ? mime.Date.UtcDateTime.AddHours(-5) : DateTime.UtcNow.AddHours(-5)
                    });
                }
                imap.Disconnect(true);
            }
            return res;
        }

        public static List<CorreoImapMensajeDto> LeerSatjeImap(string imapHost, int imapPort, string correo, string clave, int maxMensajes = 15)
        {
            var res = new List<CorreoImapMensajeDto>();
            using (var imap = new ImapClient())
            {
                imap.Timeout = 25000;
                imap.SslProtocols = SslProtocols.Tls12;
                var secOpt = (imapPort == 143) ? SecureSocketOptions.StartTls : SecureSocketOptions.SslOnConnect;
                imap.Connect(imapHost, imapPort > 0 ? imapPort : 993, secOpt);
                imap.Authenticate(correo, clave);
                var inbox = imap.Inbox;
                inbox.Open(FolderAccess.ReadOnly);
                var query = SearchQuery.DeliveredAfter(DateTime.UtcNow.AddDays(-14)).And(
                    SearchQuery.SubjectContains("satje")
                        .Or(SearchQuery.SubjectContains("funcion judicial"))
                        .Or(SearchQuery.SubjectContains("casillero"))
                        .Or(SearchQuery.SubjectContains("providencia"))
                        .Or(SearchQuery.SubjectContains("citacion"))
                        .Or(SearchQuery.BodyContains("satje"))
                        .Or(SearchQuery.BodyContains("funcionjudicial"))
                        .Or(SearchQuery.BodyContains("casillero judicial")));
                var uids = inbox.Search(query);
                int start = Math.Max(0, uids.Count - maxMensajes);
                for (int i = uids.Count - 1; i >= start; i--)
                {
                    var mime = inbox.GetMessage(uids[i]);
                    string msgId = !string.IsNullOrEmpty(mime.MessageId) ? mime.MessageId : uids[i].Id.ToString();
                    string cue = !string.IsNullOrWhiteSpace(mime.TextBody) ? mime.TextBody : "";
                    if (cue.Length > 900) cue = cue.Substring(0, 900);
                    res.Add(new CorreoImapMensajeDto
                    {
                        Uid = "IMAP-" + msgId,
                        De = mime.From != null ? mime.From.ToString() : "",
                        Asunto = mime.Subject ?? "Notificación SATJE",
                        Cuerpo = cue,
                        FechaLocal = mime.Date != DateTimeOffset.MinValue ? mime.Date.UtcDateTime.AddHours(-5) : DateTime.UtcNow.AddHours(-5)
                    });
                }
                imap.Disconnect(true);
            }
            return res;
        }
    }
}
