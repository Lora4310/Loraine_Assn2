using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Identity;
using Loraine_Assn2.Models;
using Loraine_Assn2.Services;
using Loraine_Assn2.Data;
using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace Loraine_Assn2.Pages
{
    public class ResetPasswordModel : PageModel
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly PasswordValidationService _passwordValidationService;
        private readonly AuditService _auditService;
        private readonly ApplicationDbContext _context;
        private readonly IPasswordHasher<ApplicationUser> _passwordHasher;

        public ResetPasswordModel(
            UserManager<ApplicationUser> userManager,
            PasswordValidationService passwordValidationService,
            AuditService auditService,
            ApplicationDbContext context,
            IPasswordHasher<ApplicationUser> passwordHasher)
        {
            _userManager = userManager;
            _passwordValidationService = passwordValidationService;
            _auditService = auditService;
            _context = context;
            _passwordHasher = passwordHasher;
        }

        [BindProperty]
        public InputModel Input { get; set; } = new InputModel();

        public string? ErrorMessage { get; set; }
        public string? UserEmail { get; set; }

        public class InputModel
        {
            [Required(ErrorMessage = "Reset code is required")]
            [StringLength(6, MinimumLength = 6, ErrorMessage = "Code must be 6 digits")]
            [Display(Name = "Reset Code")]
            public string ResetCode { get; set; } = string.Empty;

            [Required(ErrorMessage = "New password is required")]
            [DataType(DataType.Password)]
            [Display(Name = "New Password")]
            public string NewPassword { get; set; } = string.Empty;

            [Required(ErrorMessage = "Confirm password is required")]
            [DataType(DataType.Password)]
            [Compare("NewPassword", ErrorMessage = "Passwords do not match")]
            [Display(Name = "Confirm New Password")]
            public string ConfirmPassword { get; set; } = string.Empty;
        }

        public IActionResult OnGet()
        {
            UserEmail = TempData["ResetEmail"]?.ToString();
            if (string.IsNullOrEmpty(UserEmail))
            {
                return RedirectToPage("/ForgotPassword");
            }
            TempData.Keep("ResetEmail");
            return Page();
        }

        public async Task<IActionResult> OnPostAsync()
        {
            UserEmail = TempData["ResetEmail"]?.ToString();
            if (string.IsNullOrEmpty(UserEmail))
            {
                ErrorMessage = "Session expired. Please request a new reset code.";
                return RedirectToPage("/ForgotPassword");
            }

            if (!ModelState.IsValid)
            {
                TempData.Keep("ResetEmail");
                return Page();
            }

            // Validate password strength
            var passwordStrength = _passwordValidationService.CheckPasswordStrength(Input.NewPassword);
            if (!passwordStrength.IsValid)
            {
                ErrorMessage = passwordStrength.Message;
                TempData.Keep("ResetEmail");
                return Page();
            }

            var user = await _userManager.FindByEmailAsync(UserEmail);
            if (user == null)
            {
                ErrorMessage = "User not found. Please try again.";
                return Page();
            }

            // Verify reset code
            var storedCode = await _context.TwoFactorCodes
                .Where(c => c.UserId == user.Id && !c.IsUsed && c.ExpiresAt > DateTime.UtcNow)
                .OrderByDescending(c => c.CreatedAt)
                .FirstOrDefaultAsync();

            if (storedCode == null)
            {
                ErrorMessage = "Reset code has expired. Please request a new one.";
                await _auditService.LogAsync(user.Id, "Password Reset Failed", "Code expired", HttpContext.Connection.RemoteIpAddress?.ToString());
                TempData.Keep("ResetEmail");
                return Page();
            }

            if (storedCode.Code != Input.ResetCode)
            {
                ErrorMessage = "Invalid reset code. Please try again.";
                await _auditService.LogAsync(user.Id, "Password Reset Failed", "Invalid code", HttpContext.Connection.RemoteIpAddress?.ToString());
                TempData.Keep("ResetEmail");
                return Page();
            }

            // Check password history (don't reuse recent passwords)
            var passwordHistoryCount = 2; // From config
            var recentPasswords = await _context.PasswordHistories
                .Where(ph => ph.UserId == user.Id)
                .OrderByDescending(ph => ph.CreatedAt)
                .Take(passwordHistoryCount)
                .ToListAsync();

            foreach (var oldPassword in recentPasswords)
            {
                var verificationResult = _passwordHasher.VerifyHashedPassword(user, oldPassword.PasswordHash, Input.NewPassword);
                if (verificationResult == PasswordVerificationResult.Success)
                {
                    ErrorMessage = $"Cannot reuse any of your last {passwordHistoryCount} passwords. Please choose a different password.";
                    TempData.Keep("ResetEmail");
                    return Page();
                }
            }

            // Mark code as used
            storedCode.IsUsed = true;
            storedCode.UsedAt = DateTime.UtcNow;

            // Save current password to history
            var passwordHistory = new PasswordHistory
            {
                UserId = user.Id,
                PasswordHash = user.PasswordHash!,
                CreatedAt = DateTime.UtcNow
            };
            _context.PasswordHistories.Add(passwordHistory);

            // Update password
            var token = await _userManager.GeneratePasswordResetTokenAsync(user);
            var result = await _userManager.ResetPasswordAsync(user, token, Input.NewPassword);

            if (result.Succeeded)
            {
                user.LastPasswordChangedDate = DateTime.UtcNow;
                await _userManager.UpdateAsync(user);
                await _context.SaveChangesAsync();

                await _auditService.LogAsync(user.Id, "Password Reset Successful", "Password changed via reset", HttpContext.Connection.RemoteIpAddress?.ToString());

                TempData["SuccessMessage"] = "Your password has been reset successfully. Please login with your new password.";
                TempData.Remove("ResetEmail");
                return RedirectToPage("/Login");
            }

            foreach (var error in result.Errors)
            {
                ErrorMessage += error.Description + " ";
            }

            TempData.Keep("ResetEmail");
            return Page();
        }
    }
}
