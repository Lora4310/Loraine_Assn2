using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Authorization;
using Loraine_Assn2.Models;
using Loraine_Assn2.Services;
using Loraine_Assn2.Data;
using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace Loraine_Assn2.Pages
{
    [Authorize]
    public class ChangePasswordModel : PageModel
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly PasswordValidationService _passwordValidationService;
        private readonly ApplicationDbContext _context;
        private readonly AuditService _auditService;
        private readonly IConfiguration _configuration;

        public ChangePasswordModel(
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            PasswordValidationService passwordValidationService,
            ApplicationDbContext context,
            AuditService auditService,
            IConfiguration configuration)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _passwordValidationService = passwordValidationService;
            _context = context;
            _auditService = auditService;
            _configuration = configuration;
        }

        [BindProperty]
        public InputModel Input { get; set; } = new InputModel();

        public string? ErrorMessage { get; set; }
        public string? SuccessMessage { get; set; }

        public class InputModel
        {
            [Required(ErrorMessage = "Current password is required")]
            [DataType(DataType.Password)]
            [Display(Name = "Current Password")]
            public string CurrentPassword { get; set; } = string.Empty;

            [Required(ErrorMessage = "New password is required")]
            [DataType(DataType.Password)]
            [Display(Name = "New Password")]
            public string NewPassword { get; set; } = string.Empty;

            [Required(ErrorMessage = "Confirm password is required")]
            [DataType(DataType.Password)]
            [Compare("NewPassword", ErrorMessage = "New password and confirmation do not match")]
            [Display(Name = "Confirm New Password")]
            public string ConfirmPassword { get; set; } = string.Empty;
        }

        public void OnGet()
        {
        }

        public async Task<IActionResult> OnPostAsync()
        {
            if (!ModelState.IsValid)
            {
                return Page();
            }

            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return RedirectToPage("/Login");
            }

            // Server-side password validation
            var passwordStrength = _passwordValidationService.CheckPasswordStrength(Input.NewPassword);
            if (!passwordStrength.IsValid)
            {
                ErrorMessage = passwordStrength.Message;
                return Page();
            }

            // Check minimum password age
            var minPasswordAgeMinutes = _configuration.GetValue<int>("AccountPolicies:MinPasswordAgeMinutes", 5);
            if (user.LastPasswordChangedDate.HasValue)
            {
                var timeSinceLastChange = DateTime.UtcNow - user.LastPasswordChangedDate.Value;
                if (timeSinceLastChange.TotalMinutes < minPasswordAgeMinutes)
                {
                    var remainingMinutes = minPasswordAgeMinutes - timeSinceLastChange.TotalMinutes;
                    ErrorMessage = $"You cannot change your password yet. Please wait {Math.Ceiling(remainingMinutes)} more minute(s).";
                    return Page();
                }
            }

            // Check password history (prevent reuse)
            var passwordHistoryCount = _configuration.GetValue<int>("AccountPolicies:PasswordHistoryCount", 2);
            var recentPasswords = await _context.PasswordHistories
                .Where(ph => ph.UserId == user.Id)
                .OrderByDescending(ph => ph.CreatedAt)
                .Take(passwordHistoryCount)
                .ToListAsync();

            var passwordHasher = new PasswordHasher<ApplicationUser>();
            foreach (var oldPassword in recentPasswords)
            {
                var result = passwordHasher.VerifyHashedPassword(user, oldPassword.PasswordHash, Input.NewPassword);
                if (result == PasswordVerificationResult.Success)
                {
                    ErrorMessage = $"You cannot reuse any of your last {passwordHistoryCount} passwords.";
                    return Page();
                }
            }

            // Change password
            var changeResult = await _userManager.ChangePasswordAsync(user, Input.CurrentPassword, Input.NewPassword);

            if (changeResult.Succeeded)
            {
                // Save current password to history
                var currentPasswordHash = user.PasswordHash;
                if (!string.IsNullOrEmpty(currentPasswordHash))
                {
                    var passwordHistory = new PasswordHistory
                    {
                        UserId = user.Id,
                        PasswordHash = currentPasswordHash,
                        CreatedAt = DateTime.UtcNow
                    };
                    _context.PasswordHistories.Add(passwordHistory);
                }

                // Update last password changed date
                user.LastPasswordChangedDate = DateTime.UtcNow;
                await _userManager.UpdateAsync(user);

                await _context.SaveChangesAsync();

                await _auditService.LogAsync(user.Id, "Password Changed", null, HttpContext.Connection.RemoteIpAddress?.ToString());

                await _signInManager.RefreshSignInAsync(user);

                SuccessMessage = "Your password has been changed successfully.";
                ModelState.Clear();
                Input = new InputModel();
                return Page();
            }

            foreach (var error in changeResult.Errors)
            {
                ErrorMessage += error.Description + " ";
            }

            return Page();
        }
    }
}
