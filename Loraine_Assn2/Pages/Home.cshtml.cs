using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Authorization;
using Loraine_Assn2.Models;
using Loraine_Assn2.Services;
using Loraine_Assn2.Data;
using Microsoft.EntityFrameworkCore;
using reCAPTCHA.AspNetCore;

namespace Loraine_Assn2.Pages
{
    [Authorize]
    public class HomeModel : PageModel
    {
private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly EncryptionService _encryptionService;
        private readonly SessionService _sessionService;
        private readonly AuditService _auditService;
        private readonly ApplicationDbContext _context;
    private readonly IRecaptchaService _recaptchaService;
        private readonly IConfiguration _configuration;

        public HomeModel(
            UserManager<ApplicationUser> userManager,
    SignInManager<ApplicationUser> signInManager,
    EncryptionService encryptionService,
     SessionService sessionService,
 AuditService auditService,
          ApplicationDbContext context,
      IRecaptchaService recaptchaService,
            IConfiguration configuration)
   {
            _userManager = userManager;
         _signInManager = signInManager;
            _encryptionService = encryptionService;
     _sessionService = sessionService;
   _auditService = auditService;
            _context = context;
            _recaptchaService = recaptchaService;
            _configuration = configuration;
        }

        public new ApplicationUser? User { get; set; }
        public string? DecryptedNRIC { get; set; }
        public string? DecodedWhoAmI { get; set; }
        public string? SessionId { get; set; }
      public string? SessionCreated { get; set; }
        public List<AuditLog> AuditLogs { get; set; } = new List<AuditLog>();
        public string RecaptchaSiteKey => _configuration["RecaptchaSettings:SiteKey"] ?? "";

        public async Task<IActionResult> OnGetAsync()
    {
            // FORCE SESSION CHECK - NO USER CONFIRMATION
            if (!_sessionService.IsSessionValid())
     {
            await ForceLogoutAsync("Session expired - 5 minutes timeout reached");
        return RedirectToPage("/Login", new { timeout = true, tz = "Singapore" });
       }

       var userId = _sessionService.GetSession("UserId");
     if (string.IsNullOrEmpty(userId))
  {
        await ForceLogoutAsync("Session userId not found");
       return RedirectToPage("/Login");
            }

 User = await _userManager.FindByIdAsync(userId);
            if (User == null)
        {
 await ForceLogoutAsync("User not found");
  return RedirectToPage("/Login");
        }

   // FORCE CHECK for session mismatch (multiple device detection)
      var storedSessionId = _sessionService.GetSession("SessionId");
            if (!string.IsNullOrEmpty(User.CurrentSessionId) && 
  !string.IsNullOrEmpty(storedSessionId) && 
        User.CurrentSessionId != storedSessionId)
       {
         await _auditService.LogAsync(userId, "FORCE Session Terminated", 
  "Multiple login detected - automatic logout enforced", 
         HttpContext.Connection.RemoteIpAddress?.ToString());
           await ForceLogoutAsync("Multiple login detected");
           return RedirectToPage("/Login");
 }

     // Additional security check - validate session age
            var sessionAge = _sessionService.GetSessionAge();
    var maxSessionMinutes = _configuration.GetValue<int>("AccountPolicies:SessionTimeoutMinutes", 5);
   if (sessionAge.HasValue && sessionAge.Value.TotalMinutes >= maxSessionMinutes)
            {
       await _auditService.LogAsync(userId, "FORCE Session Expired", 
      $"Session age {sessionAge.Value.TotalMinutes:F1} minutes exceeded {maxSessionMinutes} minute limit", 
           HttpContext.Connection.RemoteIpAddress?.ToString());
 await ForceLogoutAsync($"Session exceeded {maxSessionMinutes} minute limit");
        return RedirectToPage("/Login", new { timeout = true, tz = "Singapore" });
     }

       // Decrypt NRIC
  if (!string.IsNullOrEmpty(User.EncryptedNRIC))
      {
   try
{
              DecryptedNRIC = _encryptionService.Decrypt(User.EncryptedNRIC);
                }
       catch
        {
        DecryptedNRIC = "Error decrypting NRIC";
                }
            }

            // Decode WhoAmI safely - don't decode HTML to prevent XSS
            if (!string.IsNullOrEmpty(User.WhoAmI))
       {
      // Keep as stored (already HTML-encoded) - Razor will safely display it
     DecodedWhoAmI = User.WhoAmI;
    }

            // Set session information
            SessionId = _sessionService.GetSession("SessionId");
            SessionCreated = _sessionService.GetSession("SessionCreatedAt");
  
       // Pass session ID to Layout for JavaScript session monitor
     ViewData["SessionId"] = User.CurrentSessionId ?? SessionId ?? "";

            // Get recent audit logs
     AuditLogs = await _context.AuditLogs
                .Where(a => a.UserId == userId)
      .OrderByDescending(a => a.Timestamp)
     .Take(10)
          .ToListAsync();

    // Update activity to extend session
     _sessionService.UpdateActivity();

    return Page();
        }

        public async Task<IActionResult> OnPostLogoutAsync(string? recaptchaToken = null)
        {
            // Validate reCAPTCHA only if configured
       var siteKey = _configuration["RecaptchaSettings:SiteKey"];
        if (!string.IsNullOrEmpty(siteKey) && siteKey != "your-recaptcha-site-key")
    {
      if (!string.IsNullOrEmpty(recaptchaToken))
          {
                 try
       {
          var recaptchaResult = await _recaptchaService.Validate(recaptchaToken);
    if (!recaptchaResult.success || recaptchaResult.score < 0.5)
           {
         // Log but don't prevent logout for security
    Console.WriteLine("reCAPTCHA validation failed on logout");
            }
      }
     catch (Exception ex)
 {
            Console.WriteLine($"reCAPTCHA error on logout: {ex.Message}");
        }
        }
    }

 await ForceLogoutAsync("User manually logged out");
       return RedirectToPage("/Login");
  }

        private async Task ForceLogoutAsync(string reason)
        {
        var userId = _sessionService.GetSession("UserId");

            if (!string.IsNullOrEmpty(userId))
     {
     var user = await _userManager.FindByIdAsync(userId);
          if (user != null)
             {
  // FORCE clear session data
       user.CurrentSessionId = null;
     user.SessionCreatedAt = null;
          await _userManager.UpdateAsync(user);

        await _auditService.LogAsync(userId, "FORCE Logout", 
        $"Automatic logout: {reason}", 
      HttpContext.Connection.RemoteIpAddress?.ToString());
            }
  }

        // FORCE sign out
            await _signInManager.SignOutAsync();
            _sessionService.ForceLogout();
      }
    }
}
