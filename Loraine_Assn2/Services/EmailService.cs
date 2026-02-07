using System.Net;
using System.Net.Mail;

namespace Loraine_Assn2.Services
{
    public class EmailService
    {
        private readonly IConfiguration _configuration;
        private readonly ILogger<EmailService> _logger;

        public EmailService(IConfiguration configuration, ILogger<EmailService> logger)
        {
            _configuration = configuration;
            _logger = logger;
        }

        public async Task<bool> SendEmailAsync(string toEmail, string subject, string body)
        {
            try
            {
                var smtpServer = _configuration["EmailSettings:SmtpServer"] ?? "smtp.gmail.com";
                var smtpPort = _configuration.GetValue<int>("EmailSettings:SmtpPort", 587);
                var fromEmail = _configuration["EmailSettings:FromEmail"] ?? "";
                var fromPassword = _configuration["EmailSettings:FromPassword"] ?? "";
                var fromName = _configuration["EmailSettings:FromName"] ?? "Ace Job Agency";

                // Validation
                if (string.IsNullOrEmpty(fromEmail) || string.IsNullOrEmpty(fromPassword))
                {
                    _logger.LogWarning("Email settings not configured properly");
                    return false;
                }

                using (var client = new SmtpClient(smtpServer, smtpPort))
                {
                    client.EnableSsl = true;
                    client.UseDefaultCredentials = false;
                    client.Credentials = new NetworkCredential(fromEmail, fromPassword);

                    var mailMessage = new MailMessage
                    {
                        From = new MailAddress(fromEmail, fromName),
                        Subject = subject,
                        Body = body,
                        IsBodyHtml = true
                    };

                    mailMessage.To.Add(toEmail);

                    await Task.Run(() => client.Send(mailMessage));
                    _logger.LogInformation($"Email sent successfully to {toEmail}");
                    return true;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError($"Failed to send email to {toEmail}: {ex.Message}");
                return false;
            }
        }

        public async Task<bool> Send2FACodeAsync(string toEmail, string code, string userName)
        {
            var subject = "Your 2FA Verification Code - Ace Job Agency";
            
            var body = $@"
<!DOCTYPE html>
<html>
<head>
    <style>
        body {{ font-family: Arial, sans-serif; line-height: 1.6; color: #333; }}
        .container {{ max-width: 600px; margin: 0 auto; padding: 20px; }}
        .header {{ background-color: #007bff; color: white; padding: 20px; text-align: center; }}
        .content {{ background-color: #f9f9f9; padding: 30px; border: 1px solid #ddd; }}
        .code {{ font-size: 32px; font-weight: bold; color: #007bff; text-align: center; 
                 letter-spacing: 5px; padding: 20px; background-color: #fff; 
                 border: 2px dashed #007bff; margin: 20px 0; }}
        .footer {{ text-align: center; padding: 20px; font-size: 12px; color: #666; }}
        .warning {{ color: #dc3545; font-weight: bold; }}
    </style>
</head>
<body>
    <div class='container'>
        <div class='header'>
            <h1>Ace Job Agency</h1>
            <p>Two-Factor Authentication</p>
        </div>
        <div class='content'>
            <h2>Hello {userName},</h2>
            <p>You have requested to login to your Ace Job Agency account.</p>
            <p>Your verification code is:</p>
            <div class='code'>{code}</div>
            <p><strong>This code will expire in 5 minutes.</strong></p>
            <p class='warning'>?? If you did not request this code, please ignore this email and contact support immediately.</p>
            <p>For security reasons, never share this code with anyone.</p>
        </div>
        <div class='footer'>
            <p>© {DateTime.Now.Year} Ace Job Agency. All rights reserved.</p>
            <p>This is an automated message. Please do not reply to this email.</p>
        </div>
    </div>
</body>
</html>";

            return await SendEmailAsync(toEmail, subject, body);
        }

        public string GenerateVerificationCode()
        {
            var random = new Random();
            return random.Next(100000, 999999).ToString();
        }
    }
}
