using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Identity;
using Loraine_Assn2.Models;
using Loraine_Assn2.Services;
using Microsoft.AspNetCore.Authorization;

namespace Loraine_Assn2.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize] // Require authentication for all API endpoints
    [AutoValidateAntiforgeryToken] // Validate anti-forgery tokens for state-changing requests
    public class SessionController : ControllerBase
    {
        private readonly SessionService _sessionService;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly AuditService _auditService;

        public SessionController(
     SessionService sessionService,
          UserManager<ApplicationUser> userManager,
      AuditService auditService)
    {
       _sessionService = sessionService;
            _userManager = userManager;
            _auditService = auditService;
   }

        [HttpPost("update-activity")]
    public IActionResult UpdateActivity()
        {
     try
   {
        if (User.Identity?.IsAuthenticated == true)
    {
     _sessionService.UpdateActivity();
      return Ok(new { success = true, timestamp = DateTime.UtcNow });
          }
         return Unauthorized(new { success = false, message = "Not authenticated" });
       }
      catch
      {
     return BadRequest(new { success = false, message = "Failed to update activity" });
 }
        }

        [HttpPost("validate")]
        public async Task<IActionResult> ValidateSession([FromBody] SessionValidationRequest request)
     {
       try
    {
      if (User.Identity?.IsAuthenticated != true)
   {
        return Ok(new { valid = false, reason = "Not authenticated" });
       }

   var user = await _userManager.GetUserAsync(User);
   if (user == null)
            {
          return Ok(new { valid = false, reason = "User not found" });
     }

    // Check if session is still valid
         var isSessionValid = _sessionService.IsSessionValid();
            if (!isSessionValid)
         {
    await _auditService.LogAsync(user.Id, "Session Expired", "5-minute timeout reached", 
      HttpContext.Connection.RemoteIpAddress?.ToString());
         return Ok(new { valid = false, reason = "Session expired" });
       }

 // Check for multiple logins (compare session IDs)
      var isValidLogin = _sessionService.ValidateMultipleLoginPrevention(user.Id, request.SessionId);
 if (!isValidLogin)
        {
await _auditService.LogAsync(user.Id, "Multiple Login Detected", 
        $"Session {request.SessionId} invalidated by newer login", 
                   HttpContext.Connection.RemoteIpAddress?.ToString());
       return Ok(new { valid = false, reason = "Multiple login detected" });
}

     // Check database session ID match
      if (user.CurrentSessionId != request.SessionId)
    {
      await _auditService.LogAsync(user.Id, "Session Mismatch", 
 "Client session doesn't match server session", 
 HttpContext.Connection.RemoteIpAddress?.ToString());
     return Ok(new { valid = false, reason = "Session mismatch" });
                }

            return Ok(new { 
  valid = true, 
        sessionAge = _sessionService.GetSessionAge()?.TotalMinutes,
             timeZone = "Singapore"
       });
            }
       catch (Exception ex)
       {
    return StatusCode(500, new { valid = false, reason = "Server error", error = ex.Message });
      }
   }

    [HttpPost("logout")]
      public async Task<IActionResult> LogoutSession()
        {
try
            {
   if (User.Identity?.IsAuthenticated == true)
     {
      var user = await _userManager.GetUserAsync(User);
      if (user != null)
         {
   // Clear server session
       user.CurrentSessionId = null;
    user.SessionCreatedAt = null;
        await _userManager.UpdateAsync(user);

   await _auditService.LogAsync(user.Id, "Session Terminated", 
"User logged out via API", 
   HttpContext.Connection.RemoteIpAddress?.ToString());
 }

    _sessionService.ClearSession();
      }

        return Ok(new { success = true, message = "Session terminated" });
     }
            catch
      {
     return BadRequest(new { success = false, message = "Failed to terminate session" });
   }
        }
    }

    public class SessionValidationRequest
    {
  public string SessionId { get; set; } = string.Empty;
  }
}