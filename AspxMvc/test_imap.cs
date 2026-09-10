using System;
using MailKit.Net.Imap;
using MailKit;
using MailKit.Security;

class Program {
    static void Main() {
        try {
            using (var client = new ImapClient()) {
                client.ServerCertificateValidationCallback = (s, c, h, e) => true;
                client.Connect("mail.numerosasesores.com", 993, SecureSocketOptions.SslOnConnect);
                client.Authenticate("mvaca@numerosasesores.com", "your_password_here"); // I don't know the password, but the connection should succeed to greeting at least!
                Console.WriteLine("Connect success!");
            }
        } catch (Exception ex) {
            Console.WriteLine(ex.Message);
        }
    }
}