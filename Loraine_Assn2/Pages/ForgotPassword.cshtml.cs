using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Identity;
using Loraine_Assn2.Models;
using Loraine_Assn2.Services;
using Loraine_Assn2.Data;
using System.ComponentModel.DataAnnotations;
using reCAPTCHA.AspNetCore;
using Microsoft.EntityFrameworkCore;

namespace Loraine_Assn2.Pages
{
    public class ForgotPasswordModel : PageModel
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly EmailService _emailService;
        private readonly AuditService _auditService;
        private readonly ApplicationDbContext _context;
        private readonly IRecaptchaService _recaptchaService;
        private readonly IConfiguration _configuration;

        public ForgotPasswordModel(
            UserManager<ApplicationUser> userManager,
            EmailService emailService,
            AuditService auditService,
            ApplicationDbContext context,
            IRecaptchaService recaptchaService,
            IConfiguration configuration)
        {
            _userManager = userManager;
            _emailService = emailService;
            _auditService = auditService;
            _context = context;
            _recaptchaService = recaptchaService;
            _configuration = configuration;
        }

        [BindProperty]
        public InputModel Input { get; set; } = new InputModel();

        public string? ErrorMessage { get; set; }
        public string? SuccessMessage { get; set; }
        public string RecaptchaSiteKey => _configuration["RecaptchaSettings:SiteKey"] ?? "";

        public class InputModel
        {
            [Required(ErrorMessage = "Email is required")]
            [EmailAddress(ErrorMessage = "Invalid email address")]
            [Display(Name = "Email Address")]
            public string Email { get; set; } = string.Empty;
        }

        public void OnGet()
        {
        }

        public async Task<IActionResult> OnPostAsync(string? recaptchaToken)
        {
            // Validate reCAPTCHA
            var siteKey = _configuration["RecaptchaSettings:SiteKey"];
            if (!string.IsNullOrEmpty(siteKey) && siteKey != "your-recaptcha-site-key")
            {
                if (string.IsNullOrEmpty(recaptchaToken))
                {
                    ErrorMessage = "reCAPTCHA validation is required. Please try again.";
                    return Page();
                }

                try
                {
                    var recaptchaResult = await _recaptchaService.Validate(recaptchaToken);
                    if (!recaptchaResult.success || recaptchaResult.score < 0.5)
                    {
                        ErrorMessage = "reCAPTCHA validation failed. Please try again.";
                        await _auditService.LogAsync("Anonymous", "Password Reset Failed", "reCAPTCHA failed", HttpContext.Connection.RemoteIpAddress?.ToString());
                        return Page();
                    }
                }
                catch
                {
                    ErrorMessage = "reCAPTCHA validation error. Please try again.";
                    return Page();
                }
            }

            if (!ModelState.IsValid)
            {
                return Page();
            }

            var user = await _userManager.FindByEmailAsync(Input.Email);

            // Always show success message (security: don't reveal if email exists)
            SuccessMessage = "If an account exists with this email, you will receive a password reset code shortly.";

            if (user == null)
            {
                await _auditService.LogAsync("Anonymous", "Password Reset Requested", $"Email not found: {Input.Email}", HttpContext.Connection.RemoteIpAddress?.ToString());
                return Page();
            }

            // Generate 6-digit reset code
            var resetCode = _emailService.GenerateVerificationCode();
            var expiryMinutes = _configuration.GetValue<int>("AccountPolicies:TwoFactorCodeExpiryMinutes", 5);

            // Store reset code in TwoFactorCodes table
            var passwordResetCode = new TwoFactorCode
            {
                UserId = user.Id,
                Code = resetCode,
                CreatedAt = DateTime.UtcNow,
                ExpiresAt = DateTime.UtcNow.AddMinutes(expiryMinutes),
                IsUsed = false,
                IPAddress = HttpContext.Connection.RemoteIpAddress?.ToString()
            };

            _context.TwoFactorCodes.Add(passwordResetCode);
            await _context.SaveChangesAsync();

            // Send email with reset code
            var emailSent = await SendPasswordResetEmailAsync(user.Email!, resetCode, $"{user.FirstName} {user.LastName}");

            if (emailSent)
            {
                await _auditService.LogAsync(user.Id, "Password Reset Code Sent", $"Code sent to {user.Email}", HttpContext.Connection.RemoteIpAddress?.ToString());
                
                // Redirect to reset password page with email
                TempData["ResetEmail"] = Input.Email;
                return RedirectToPage("/ResetPassword");
            }
            else
            {
                ErrorMessage = "Failed to send reset code. Please try again.";
                await _auditService.LogAsync(user.Id, "Password Reset Email Failed", "Could not send email", HttpContext.Connection.RemoteIpAddress?.ToString());
            }

            return Page();
        }

        private async Task<bool> SendPasswordResetEmailAsync(string toEmail, string code, string userName)
        {
            var subject = "Password Reset Code - Ace Job Agency";

            var body = $@"
<!DOCTYPE html>
<html>
<head>
    <style>
        body {{ font-family: Arial, sans-serif; line-height: 1.6; color: #333; }}
        .container {{ max-width: 600px; margin: 0 auto; padding: 20px; }}
        .header {{ background-color: #dc2626; color: white; padding: 20px; text-align: center; }}
        .content {{ background-color: #f9f9f9; padding: 30px; border: 1px solid #ddd; }}
        .code {{ font-size: 32px; font-weight: bold; color: #dc2626; text-align: center; 
                 letter-spacing: 5px; padding: 20px; background-color: #fff; 
                 border: 2px dashed #dc2626; margin: 20px 0; }}
        .footer {{ text-align: center; padding: 20px; font-size: 12px; color: #666; }}
        .warning {{ color: #dc2626; font-weight: bold; }}
    </style>
</head>
<body>
    <div class='container'>
        <div class='header'>
            <h1>Ace Job Agency</h1>
            <p>Password Reset Request</p>
        </div>
        <div class='content'>
            <h2>Hello {userName},</h2>
            <p>You have requested to reset your password.</p>
            <p>Your password reset code is:</p>
            <div class='code'>{code}</div>
            <p><strong>This code will expire in 5 minutes.</strong></p>
            <p class='warning'>?? If you did not request this password reset, please ignore this email and your password will remain unchanged.</p>
            <p>For security reasons, never share this code with anyone.</p>
        </div>
        <div class='footer'>
            <p>© {DateTime.Now.Year} Ace Job Agency. All rights reserved.</p>
            <p>This is an automated message. Please do not reply to this email.</p>
        </div>
    </div>
</body>
</html>";

            return await _emailService.SendEmailAsync(toEmail, subject, body);
        }
    }
}
