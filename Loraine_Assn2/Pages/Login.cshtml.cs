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
    public class LoginModel : PageModel
    {
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly AuditService _auditService;
        private readonly SessionService _sessionService;
        private readonly ApplicationDbContext _context;
        private readonly IRecaptchaService _recaptchaService;
        private readonly IConfiguration _configuration;
        private readonly EmailService _emailService;

        public LoginModel(
            SignInManager<ApplicationUser> signInManager,
            UserManager<ApplicationUser> userManager,
            AuditService auditService,
            SessionService sessionService,
            ApplicationDbContext context,
            IRecaptchaService recaptchaService,
            IConfiguration configuration,
            EmailService emailService)
        {
            _signInManager = signInManager;
            _userManager = userManager;
            _auditService = auditService;
            _sessionService = sessionService;
            _context = context;
            _recaptchaService = recaptchaService;
            _configuration = configuration;
            _emailService = emailService;
        }

        [BindProperty]
        public InputModel Input { get; set; } = new InputModel();

        [BindProperty]
        public string? TwoFactorCode { get; set; }

        public string? ErrorMessage { get; set; }
        public string? InfoMessage { get; set; }
        public string RecaptchaSiteKey => _configuration["RecaptchaSettings:SiteKey"] ?? "";
        public bool Require2FA { get; set; } = false;
        public string? UserEmail { get; set; }

        public class InputModel
        {
            [Required(ErrorMessage = "Email is required")]
            [EmailAddress]
            public string Email { get; set; } = string.Empty;

            [Required(ErrorMessage = "Password is required")]
            [DataType(DataType.Password)]
            public string Password { get; set; } = string.Empty;
        }

        public IActionResult OnGet()
        {
            if (_sessionService.IsSessionValid())
            {
                return RedirectToPage("/Home");
            }

            // Handle session timeout from Singapore timezone
            if (Request.Query.ContainsKey("timeout"))
            {
                var timezone = Request.Query["tz"].ToString();
                if (timezone == "Singapore")
                {
                    InfoMessage = "Your session has expired after 5 minutes of inactivity (Singapore time). Please login again.";
                }
                else
                {
                    InfoMessage = "Your session has timed out. Please login again.";
                }
            }

            // Check for success message from registration or password reset
            if (TempData.ContainsKey("SuccessMessage"))
            {
                ViewData["SuccessMessage"] = TempData["SuccessMessage"];
            }

            return Page();
        }

        public async Task<IActionResult> OnPostAsync(string? recaptchaToken)
        {
            // Validate reCAPTCHA only if configured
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
                        await _auditService.LogAsync("Anonymous", "Login Failed", $"reCAPTCHA failed for {Input.Email}", HttpContext.Connection.RemoteIpAddress?.ToString());
                        return Page();
                    }
                }
                catch (Exception ex)
                {
                    ErrorMessage = "reCAPTCHA validation error. Please try again.";
                    Console.WriteLine($"reCAPTCHA error: {ex.Message}");
                    return Page();
                }
            }

            if (!ModelState.IsValid)
            {
                return Page();
            }

            // Check if user exists
            var user = await _userManager.FindByEmailAsync(Input.Email);
            if (user == null)
            {
                ErrorMessage = "Invalid email or password.";
                await _auditService.LogAsync("Anonymous", "Login Failed", $"User not found: {Input.Email}", HttpContext.Connection.RemoteIpAddress?.ToString());
                return Page();
            }

            // Check if account is locked
            if (user.AccountLockedUntil.HasValue && user.AccountLockedUntil.Value > DateTime.UtcNow)
            {
                var remainingMinutes = (user.AccountLockedUntil.Value - DateTime.UtcNow).TotalMinutes;
                ErrorMessage = $"Account is locked due to multiple failed login attempts. Please try again in {Math.Ceiling(remainingMinutes)} minute(s).";
                await _auditService.LogAsync(user.Id, "Login Failed - Account Locked", null, HttpContext.Connection.RemoteIpAddress?.ToString());
                return Page();
            }

            // Auto-unlock if lockout period has passed
            if (user.AccountLockedUntil.HasValue && user.AccountLockedUntil.Value <= DateTime.UtcNow)
            {
                user.AccountLockedUntil = null;
                user.FailedLoginAttempts = 0;
                await _userManager.UpdateAsync(user);
            }

            // Verify password
            var passwordCheck = await _signInManager.CheckPasswordSignInAsync(user, Input.Password, false);
            
            if (!passwordCheck.Succeeded)
            {
                // Increment failed login attempts
                user.FailedLoginAttempts++;

                var maxAttempts = _configuration.GetValue<int>("AccountPolicies:MaxLoginAttempts", 3);
                var lockoutMinutes = _configuration.GetValue<int>("AccountPolicies:AccountLockoutMinutes", 5);

                if (user.FailedLoginAttempts >= maxAttempts)
                {
                    user.AccountLockedUntil = DateTime.UtcNow.AddMinutes(lockoutMinutes);
                    ErrorMessage = $"Account locked due to {maxAttempts} failed login attempts. Please try again after {lockoutMinutes} minutes.";
                    await _auditService.LogAsync(user.Id, "Account Locked", $"Failed attempts: {user.FailedLoginAttempts}", HttpContext.Connection.RemoteIpAddress?.ToString());
                }
                else
                {
                    var remainingAttempts = maxAttempts - user.FailedLoginAttempts;
                    ErrorMessage = $"Invalid email or password. {remainingAttempts} attempt(s) remaining.";
                    await _auditService.LogAsync(user.Id, "Login Failed", $"Failed attempt {user.FailedLoginAttempts}", HttpContext.Connection.RemoteIpAddress?.ToString());
                }

                await _userManager.UpdateAsync(user);
                return Page();
            }

            // Password is correct
            // Check if 2FA is enabled
            if (user.TwoFactorEnabled)
            {
                // Generate and send 2FA code via email
                var code = _emailService.GenerateVerificationCode();
                var expiryMinutes = _configuration.GetValue<int>("AccountPolicies:TwoFactorCodeExpiryMinutes", 5);

                // Save code to database
                var twoFactorCode = new TwoFactorCode
                {
                    UserId = user.Id,
                    Code = code,
                    CreatedAt = DateTime.UtcNow,
                    ExpiresAt = DateTime.UtcNow.AddMinutes(expiryMinutes),
                    IsUsed = false,
                    IPAddress = HttpContext.Connection.RemoteIpAddress?.ToString()
                };

                _context.TwoFactorCodes.Add(twoFactorCode);
                await _context.SaveChangesAsync();

                // Send email
                var emailSent = await _emailService.Send2FACodeAsync(user.Email!, code, $"{user.FirstName} {user.LastName}");

                if (emailSent)
                {
                    TempData["2FAEmail"] = Input.Email;
                    TempData["2FAUserId"] = user.Id;
                    Require2FA = true;
                    UserEmail = user.Email;
                    InfoMessage = $"A 6-digit verification code has been sent to {user.Email}. Please check your email and enter the code below.";
                    
                    await _auditService.LogAsync(user.Id, "2FA Code Sent", $"Code sent to {user.Email}", HttpContext.Connection.RemoteIpAddress?.ToString());
                }
                else
                {
                    ErrorMessage = "Failed to send verification code. Please try again or contact support.";
                    await _auditService.LogAsync(user.Id, "2FA Email Failed", "Could not send verification email", HttpContext.Connection.RemoteIpAddress?.ToString());
                }

                return Page();
            }
            else
            {
                // No 2FA, login directly
                await _signInManager.SignInAsync(user, isPersistent: false);
                return await CompleteLoginAsync(user);
            }
        }

        public async Task<IActionResult> OnPostVerifyCodeAsync()
        {
            // Validate TwoFactorCode manually
            if (string.IsNullOrWhiteSpace(TwoFactorCode))
            {
                ErrorMessage = "Please enter the verification code.";
                Require2FA = true;
                UserEmail = TempData["2FAEmail"]?.ToString();
                TempData.Keep("2FAEmail");
                TempData.Keep("2FAUserId");
                return Page();
            }

            if (TwoFactorCode.Length != 6 || !TwoFactorCode.All(char.IsDigit))
            {
                ErrorMessage = "Please enter a valid 6-digit code.";
                Require2FA = true;
                UserEmail = TempData["2FAEmail"]?.ToString();
                TempData.Keep("2FAEmail");
                TempData.Keep("2FAUserId");
                return Page();
            }

            var userId = TempData["2FAUserId"]?.ToString();
            if (string.IsNullOrEmpty(userId))
            {
                ErrorMessage = "Session expired. Please login again.";
                return RedirectToPage("/Login");
            }

            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
            {
                ErrorMessage = "User not found. Please login again.";
                return RedirectToPage("/Login");
            }

            // Find the most recent unused code for this user
            var storedCode = await _context.TwoFactorCodes
                .Where(c => c.UserId == userId && !c.IsUsed && c.ExpiresAt > DateTime.UtcNow)
                .OrderByDescending(c => c.CreatedAt)
                .FirstOrDefaultAsync();

            if (storedCode == null)
            {
                ErrorMessage = "Verification code has expired. Please login again to receive a new code.";
                Require2FA = true;
                UserEmail = user.Email;
                await _auditService.LogAsync(userId, "2FA Verification Failed", "Code expired", HttpContext.Connection.RemoteIpAddress?.ToString());
                return Page();
            }

            // Verify the code
            if (storedCode.Code != TwoFactorCode)
            {
                ErrorMessage = "Invalid verification code. Please try again.";
                Require2FA = true;
                UserEmail = user.Email;
                TempData.Keep("2FAEmail");
                TempData.Keep("2FAUserId");
                
                await _auditService.LogAsync(userId, "2FA Verification Failed", "Invalid code entered", HttpContext.Connection.RemoteIpAddress?.ToString());
                return Page();
            }

            // Code is valid - mark as used
            storedCode.IsUsed = true;
            storedCode.UsedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();

            // Sign in the user
            await _signInManager.SignInAsync(user, isPersistent: false);

            TempData.Remove("2FAEmail");
            TempData.Remove("2FAUserId");
            
            return await CompleteLoginAsync(user);
        }

        private async Task<IActionResult> CompleteLoginAsync(ApplicationUser user)
        {
            // Reset failed login attempts
            user.FailedLoginAttempts = 0;
            user.AccountLockedUntil = null;

            // Handle multiple login detection - invalidate previous sessions
            var previousSessionId = user.CurrentSessionId;
            
            // Create secure session with Singapore timezone
            var sessionId = Guid.NewGuid().ToString();
            user.CurrentSessionId = sessionId;
            user.SessionCreatedAt = TimeZoneInfo.ConvertTimeBySystemTimeZoneId(DateTime.UtcNow, "Singapore Standard Time");

            await _userManager.UpdateAsync(user);

            _sessionService.CreateSecureSession(user.Id, sessionId);

            // Log multiple login detection if previous session existed
            if (!string.IsNullOrEmpty(previousSessionId) && previousSessionId != sessionId)
    {
        await _auditService.LogAsync(user.Id, "Multiple Login Detected", 
          $"Previous session {previousSessionId} invalidated by new login {sessionId} (Singapore time)", 
                   HttpContext.Connection.RemoteIpAddress?.ToString());
     }

            await _auditService.LogAsync(user.Id, "Login Successful", 
        user.TwoFactorEnabled ? "With 2FA (Email) - Singapore timezone" : "Without 2FA - Singapore timezone", 
      HttpContext.Connection.RemoteIpAddress?.ToString());

            return RedirectToPage("/Home");
     }
    }
}
