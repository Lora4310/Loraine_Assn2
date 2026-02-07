using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Identity;
using Loraine_Assn2.Models;
using Loraine_Assn2.Services;
using Loraine_Assn2.Data;
using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;
using reCAPTCHA.AspNetCore;
using Microsoft.EntityFrameworkCore;

namespace Loraine_Assn2.Pages
{
    public class RegisterModel : PageModel
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly EncryptionService _encryptionService;
        private readonly PasswordValidationService _passwordValidationService;
        private readonly IWebHostEnvironment _environment;
        private readonly IRecaptchaService _recaptchaService;
        private readonly IConfiguration _configuration;
        private readonly AuditService _auditService;
        private readonly EmailService _emailService;
        private readonly ApplicationDbContext _context;

        public RegisterModel(
            UserManager<ApplicationUser> userManager,
            EncryptionService encryptionService,
            PasswordValidationService passwordValidationService,
            IWebHostEnvironment environment,
            IRecaptchaService recaptchaService,
            IConfiguration configuration,
            AuditService auditService,
            EmailService emailService,
            ApplicationDbContext context)
        {
            _userManager = userManager;
            _encryptionService = encryptionService;
            _passwordValidationService = passwordValidationService;
            _environment = environment;
            _recaptchaService = recaptchaService;
            _configuration = configuration;
            _auditService = auditService;
            _emailService = emailService;
            _context = context;
        }

        [BindProperty]
        public InputModel Input { get; set; } = new InputModel();

        public string? ErrorMessage { get; set; }
        public string? SuccessMessage { get; set; }
        public string RecaptchaSiteKey => _configuration["RecaptchaSettings:SiteKey"] ?? "";
        public bool RequireEmailVerification { get; set; } = false;
        public string? PendingEmail { get; set; }

        public class InputModel
        {
            [Required(ErrorMessage = "First Name is required")]
            [StringLength(100, ErrorMessage = "First Name cannot exceed 100 characters")]
            [RegularExpression(@"^[a-zA-Z\s]+$", ErrorMessage = "First Name can only contain letters and spaces")]
            [Display(Name = "First Name")]
            public string FirstName { get; set; } = string.Empty;

            [Required(ErrorMessage = "Last Name is required")]
            [StringLength(100, ErrorMessage = "Last Name cannot exceed 100 characters")]
            [RegularExpression(@"^[a-zA-Z\s]+$", ErrorMessage = "Last Name can only contain letters and spaces")]
            [Display(Name = "Last Name")]
            public string LastName { get; set; } = string.Empty;

            [Required(ErrorMessage = "Gender is required")]
            public string Gender { get; set; } = string.Empty;

            [Required(ErrorMessage = "NRIC is required")]
            [RegularExpression(@"^[STFG]\d{7}[A-Z]$", ErrorMessage = "Invalid NRIC format (e.g., S1234567A)")]
            public string NRIC { get; set; } = string.Empty;

            [Required(ErrorMessage = "Email is required")]
            [EmailAddress(ErrorMessage = "Invalid email address")]
            [Display(Name = "Email Address")]
            public string Email { get; set; } = string.Empty;

            [Required(ErrorMessage = "Password is required")]
            [DataType(DataType.Password)]
            public string Password { get; set; } = string.Empty;

            [Required(ErrorMessage = "Confirm Password is required")]
            [DataType(DataType.Password)]
            [Compare("Password", ErrorMessage = "Password and Confirm Password do not match")]
            [Display(Name = "Confirm Password")]
            public string ConfirmPassword { get; set; } = string.Empty;

            [Required(ErrorMessage = "Date of Birth is required")]
            [DataType(DataType.Date)]
            [Display(Name = "Date of Birth")]
            public DateTime DateOfBirth { get; set; }

            [Required(ErrorMessage = "Resume is required")]
            [Display(Name = "Resume")]
            public IFormFile? Resume { get; set; }

            [StringLength(2000, ErrorMessage = "Who Am I cannot exceed 2000 characters")]
            [Display(Name = "Who Am I")]
            public string? WhoAmI { get; set; }
        }

        public void OnGet()
        {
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
                        await _auditService.LogAsync("Anonymous", "Registration Failed", "reCAPTCHA validation failed", HttpContext.Connection.RemoteIpAddress?.ToString());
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

            // Check for duplicate email FIRST
            var existingUser = await _userManager.FindByEmailAsync(Input.Email);
            if (existingUser != null)
            {
                ErrorMessage = "An account with this email address already exists. Please use a different email or try logging in.";
                await _auditService.LogAsync("Anonymous", "Registration Failed", $"Duplicate email attempt: {Input.Email}", HttpContext.Connection.RemoteIpAddress?.ToString());
                return Page();
            }

            // Server-side password validation
            var passwordStrength = _passwordValidationService.CheckPasswordStrength(Input.Password);
            if (!passwordStrength.IsValid)
            {
                ErrorMessage = passwordStrength.Message;
                return Page();
            }

            // Validate Date of Birth
            if (Input.DateOfBirth >= DateTime.Today)
            {
                ErrorMessage = "Invalid Date of Birth.";
                return Page();
            }

            // Validate age (must be at least 18)
            var age = DateTime.Today.Year - Input.DateOfBirth.Year;
            if (Input.DateOfBirth.Date > DateTime.Today.AddYears(-age)) age--;
            if (age < 18)
            {
                ErrorMessage = "You must be at least 18 years old to register.";
                return Page();
            }

            // Validate and save resume
            string? resumePath = null;
            if (Input.Resume != null)
            {
                var allowedExtensions = new[] { ".pdf", ".docx" };
                var extension = Path.GetExtension(Input.Resume.FileName).ToLowerInvariant();

                if (!allowedExtensions.Contains(extension))
                {
                    ErrorMessage = "Only .pdf and .docx files are allowed for resume.";
                    return Page();
                }

                if (Input.Resume.Length > 5 * 1024 * 1024) // 5MB limit
                {
                    ErrorMessage = "Resume file size cannot exceed 5MB.";
                    return Page();
                }

                var uploadsFolder = Path.Combine(_environment.WebRootPath, "uploads", "resumes");
                Directory.CreateDirectory(uploadsFolder);

                var uniqueFileName = $"{Guid.NewGuid()}_{Path.GetFileName(Input.Resume.FileName)}";
                resumePath = Path.Combine(uploadsFolder, uniqueFileName);

                using (var fileStream = new FileStream(resumePath, FileMode.Create))
                {
                    await Input.Resume.CopyToAsync(fileStream);
                }

                resumePath = $"/uploads/resumes/{uniqueFileName}";
            }

            // Sanitize WhoAmI
            var sanitizedWhoAmI = Input.WhoAmI != null ? System.Net.WebUtility.HtmlEncode(Input.WhoAmI) : null;

            // Store registration data in TempData for email verification
            TempData["PendingRegistration_FirstName"] = Input.FirstName;
            TempData["PendingRegistration_LastName"] = Input.LastName;
            TempData["PendingRegistration_Gender"] = Input.Gender;
            TempData["PendingRegistration_NRIC"] = Input.NRIC;
            TempData["PendingRegistration_Email"] = Input.Email;
            TempData["PendingRegistration_Password"] = Input.Password;
            TempData["PendingRegistration_DateOfBirth"] = Input.DateOfBirth.ToString("yyyy-MM-dd");
            TempData["PendingRegistration_ResumePath"] = resumePath;
            TempData["PendingRegistration_WhoAmI"] = sanitizedWhoAmI;

            // Generate and send email verification code
            var code = _emailService.GenerateVerificationCode();
            var expiryMinutes = _configuration.GetValue<int>("AccountPolicies:TwoFactorCodeExpiryMinutes", 5);

            // Save verification code to database (reusing TwoFactorCode table)
            var verificationCode = new TwoFactorCode
            {
                UserId = "PENDING_" + Input.Email, // Temporary userId for pending registration
                Code = code,
                CreatedAt = DateTime.UtcNow,
                ExpiresAt = DateTime.UtcNow.AddMinutes(expiryMinutes),
                IsUsed = false,
                IPAddress = HttpContext.Connection.RemoteIpAddress?.ToString()
            };

            _context.TwoFactorCodes.Add(verificationCode);
            await _context.SaveChangesAsync();

            // Send verification email
            var emailSent = await _emailService.Send2FACodeAsync(Input.Email, code, $"{Input.FirstName} {Input.LastName}");

            if (emailSent)
            {
                RequireEmailVerification = true;
                PendingEmail = Input.Email;
                TempData["PendingEmail"] = Input.Email;
                
                await _auditService.LogAsync("Anonymous", "Registration - Email Verification Sent", $"Code sent to {Input.Email}", HttpContext.Connection.RemoteIpAddress?.ToString());
            }
            else
            {
                ErrorMessage = "Failed to send verification email. Please try again or contact support.";
                await _auditService.LogAsync("Anonymous", "Registration Failed", "Could not send verification email", HttpContext.Connection.RemoteIpAddress?.ToString());
            }

            return Page();
        }

        public async Task<IActionResult> OnPostVerifyEmailAsync(string? emailVerificationCode)
        {
            // Validate code input
            if (string.IsNullOrWhiteSpace(emailVerificationCode))
            {
                ErrorMessage = "Please enter the verification code.";
                RequireEmailVerification = true;
                PendingEmail = TempData["PendingEmail"]?.ToString();
                TempData.Keep();
                return Page();
            }

            if (emailVerificationCode.Length != 6 || !emailVerificationCode.All(char.IsDigit))
            {
                ErrorMessage = "Please enter a valid 6-digit code.";
                RequireEmailVerification = true;
                PendingEmail = TempData["PendingEmail"]?.ToString();
                TempData.Keep();
                return Page();
            }

            var email = TempData["PendingEmail"]?.ToString();
            if (string.IsNullOrEmpty(email))
            {
                ErrorMessage = "Session expired. Please register again.";
                return RedirectToPage("/Register");
            }

            // Find the verification code
            var storedCode = await _context.TwoFactorCodes
                .Where(c => c.UserId == "PENDING_" + email && !c.IsUsed && c.ExpiresAt > DateTime.UtcNow)
                .OrderByDescending(c => c.CreatedAt)
                .FirstOrDefaultAsync();

            if (storedCode == null)
            {
                ErrorMessage = "Verification code has expired. Please register again.";
                RequireEmailVerification = true;
                PendingEmail = email;
                return Page();
            }

            // Verify the code
            if (storedCode.Code != emailVerificationCode)
            {
                ErrorMessage = "Invalid verification code. Please try again.";
                RequireEmailVerification = true;
                PendingEmail = email;
                TempData.Keep();
                
                await _auditService.LogAsync("Anonymous", "Registration - Email Verification Failed", $"Invalid code for {email}", HttpContext.Connection.RemoteIpAddress?.ToString());
                return Page();
            }

            // Code is valid - mark as used
            storedCode.IsUsed = true;
            storedCode.UsedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();

            // Retrieve registration data from TempData
            var firstName = TempData["PendingRegistration_FirstName"]?.ToString();
            var lastName = TempData["PendingRegistration_LastName"]?.ToString();
            var gender = TempData["PendingRegistration_Gender"]?.ToString();
            var nric = TempData["PendingRegistration_NRIC"]?.ToString();
            var password = TempData["PendingRegistration_Password"]?.ToString();
            var dobString = TempData["PendingRegistration_DateOfBirth"]?.ToString();
            var resumePath = TempData["PendingRegistration_ResumePath"]?.ToString();
            var whoAmI = TempData["PendingRegistration_WhoAmI"]?.ToString();

            if (string.IsNullOrEmpty(firstName) || string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password))
            {
                ErrorMessage = "Registration data expired. Please register again.";
                return RedirectToPage("/Register");
            }

            var dateOfBirth = DateTime.Parse(dobString!);

            // Create user account
            var user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true, // Email is now verified!
                FirstName = firstName,
                LastName = lastName!,
                Gender = gender!,
                EncryptedNRIC = _encryptionService.Encrypt(nric!),
                DateOfBirth = dateOfBirth,
                ResumePath = resumePath,
                WhoAmI = whoAmI,
                LastPasswordChangedDate = DateTime.UtcNow,
                TwoFactorEnabled = true // 2FA is MANDATORY
            };

            var result = await _userManager.CreateAsync(user, password);

            if (result.Succeeded)
            {
                await _auditService.LogAsync(user.Id, "Registration Successful", $"Email: {email}, 2FA: Enabled, Email Verified", HttpContext.Connection.RemoteIpAddress?.ToString());

                TempData["SuccessMessage"] = "Registration successful! Your email has been verified. Please login with your credentials.";
                
                // Redirect to login page
                return RedirectToPage("/Login");
            }

            foreach (var error in result.Errors)
            {
                ErrorMessage += error.Description + " ";
            }

            await _auditService.LogAsync("Anonymous", "Registration Failed", $"Email: {email}, Errors: {ErrorMessage}", HttpContext.Connection.RemoteIpAddress?.ToString());

            return Page();
        }
    }
}
