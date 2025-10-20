using MailKit.Net.Smtp;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.Extensions.Options;
using MimeKit;
using MimeKit.Text;

namespace AFHP_NewsSite.Services
{
    public class EmailSender : IEmailSender
    {
        private readonly IConfigurationSection _configuration;

        public EmailSender(IConfiguration configuration)
        {
            _configuration = configuration.GetSection("Email");
        }

        public Task SendEmailAsync(string email, string subject, string htmlMessage)
        {
            string response = "";

            var sender = MailboxAddress.Parse(_configuration["SenderEmail"]);
            sender.Name = _configuration["SenderName"];

            var message = new MimeMessage() {
                Sender = sender,
                Subject = subject,
            };

            message.To.Add(MailboxAddress.Parse(email));
            message.From.Add(message.Sender);

            // We will say we are sending HTML. But there are options for plaintext etc.
            message.Body = new TextPart(TextFormat.Html) { Text = htmlMessage };

            using (var emailClient = new SmtpClient())
            {
                try
                {
                    // The last parameter here is to use SSL
                    emailClient.Connect(_configuration["SmtpServer"], Convert.ToInt32(_configuration["SmtpPort"]), true);
                }
                catch (SmtpCommandException ex)
                {
                    response = "Error trying to connect:" + ex.Message + " StatusCode: " + ex.StatusCode;
                    return Task.FromResult(response);
                }
                catch (SmtpProtocolException ex)
                {
                    response = "Protocol error while trying to connect:" + ex.Message;
                    return Task.FromResult(response);
                }

                // Remove any OAuth functionality as we won't be using it now
                emailClient.AuthenticationMechanisms.Remove("XOAUTH2");

                emailClient.Authenticate(_configuration["SmtpUsername"], _configuration["SmtpPassword"]);
                try
                {
                    emailClient.Send(message);
                }
                catch (SmtpCommandException ex)
                {
                    response = "Error sending message: " + ex.Message + " StatusCode: " + ex.StatusCode;
                    switch (ex.ErrorCode)
                    {
                        case SmtpErrorCode.RecipientNotAccepted:
                            response += " Recipient not accepted: " + ex.Mailbox;
                            break;
                        case SmtpErrorCode.SenderNotAccepted:
                            response += " Sender not accepted: " + ex.Mailbox;
                            Console.WriteLine("\tSender not accepted: {0}", ex.Mailbox);
                            break;
                        case SmtpErrorCode.MessageNotAccepted:
                            response += " Message not accepted.";
                            break;
                    }
                }

                emailClient.Disconnect(true);
            }

            return Task.CompletedTask;
        }
    }
}
