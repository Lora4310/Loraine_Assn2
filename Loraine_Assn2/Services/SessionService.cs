using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;

namespace Loraine_Assn2.Services
{
    public class SessionService
    {
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly IConfiguration _configuration;

        public SessionService(IHttpContextAccessor httpContextAccessor, IConfiguration configuration)
        {
            _httpContextAccessor = httpContextAccessor;
            _configuration = configuration;
        }

        public void SetSession(string key, string value)
        {
            _httpContextAccessor.HttpContext?.Session.SetString(key, value);
        }

        public string? GetSession(string key)
        {
            return _httpContextAccessor.HttpContext?.Session.GetString(key);
        }

        public void RemoveSession(string key)
        {
            _httpContextAccessor.HttpContext?.Session.Remove(key);
        }

        public void ClearSession()
        {
            _httpContextAccessor.HttpContext?.Session.Clear();
        }

        public bool IsSessionValid()
        {
            var userId = GetSession("UserId");
            var sessionId = GetSession("SessionId");
            var sessionCreated = GetSession("SessionCreatedAt");

            if (string.IsNullOrEmpty(userId) || string.IsNullOrEmpty(sessionId) || string.IsNullOrEmpty(sessionCreated))
                return false;

            if (DateTime.TryParse(sessionCreated, out DateTime createdAt))
            {
                // Get timeout from configuration (Singapore timezone - 5 minutes)
                var sessionTimeoutMinutes = _configuration.GetValue<int>("AccountPolicies:SessionTimeoutMinutes", 5);
                var sessionTimeout = TimeSpan.FromMinutes(sessionTimeoutMinutes);

                // Convert to Singapore time for consistency
                var singaporeTime = TimeZoneInfo.ConvertTimeBySystemTimeZoneId(DateTime.UtcNow, "Singapore Standard Time");
                var singaporeCreatedAt = TimeZoneInfo.ConvertTimeBySystemTimeZoneId(createdAt, "Singapore Standard Time");

                if (singaporeTime - singaporeCreatedAt > sessionTimeout)
                {
                    // Session has expired - clear it immediately
                    ClearSession();
                    return false;
                }
            }

            return true;
        }

        public bool IsSessionValid(string userId, string sessionId)
        {
            var storedUserId = GetSession("UserId");
            var storedSessionId = GetSession("SessionId");
            var sessionCreated = GetSession("SessionCreatedAt");

            // Check if session matches current user and session
            if (storedUserId != userId || storedSessionId != sessionId)
            {
                // Invalid session - clear it
                ClearSession();
                return false;
            }

            if (string.IsNullOrEmpty(sessionCreated))
            {
                ClearSession();
                return false;
            }

            if (DateTime.TryParse(sessionCreated, out DateTime createdAt))
            {
                var sessionTimeoutMinutes = _configuration.GetValue<int>("AccountPolicies:SessionTimeoutMinutes", 5);
                var sessionTimeout = TimeSpan.FromMinutes(sessionTimeoutMinutes);

                // Singapore timezone check
                var singaporeTime = TimeZoneInfo.ConvertTimeBySystemTimeZoneId(DateTime.UtcNow, "Singapore Standard Time");
                var singaporeCreatedAt = TimeZoneInfo.ConvertTimeBySystemTimeZoneId(createdAt, "Singapore Standard Time");

                if (singaporeTime - singaporeCreatedAt > sessionTimeout)
                {
                    // Session has expired - clear it immediately
                    ClearSession();
                    return false;
                }
            }

            return true;
        }

        public void CreateSecureSession(string userId, string sessionId)
        {
            SetSession("UserId", userId);
            SetSession("SessionId", sessionId);

            // Store in Singapore timezone
            var singaporeTime = TimeZoneInfo.ConvertTimeBySystemTimeZoneId(DateTime.UtcNow, "Singapore Standard Time");
            SetSession("SessionCreatedAt", singaporeTime.ToString("o"));
            SetSession("LastActivity", singaporeTime.ToString("o"));
            SetSession("TimeZone", "Singapore");
        }

        public void UpdateActivity()
        {
            // Update last activity in Singapore timezone
            var singaporeTime = TimeZoneInfo.ConvertTimeBySystemTimeZoneId(DateTime.UtcNow, "Singapore Standard Time");
            SetSession("LastActivity", singaporeTime.ToString("o"));
        }

        public bool ValidateMultipleLoginPrevention(string userId, string sessionId)
        {
            var storedUserId = GetSession("UserId");
            var storedSessionId = GetSession("SessionId");

            // If stored session doesn't match, this is a different login
            var isValid = storedUserId == userId && storedSessionId == sessionId;

            if (!isValid)
            {
                // Invalid session - clear it
                ClearSession();
            }

            return isValid;
        }

        public void InvalidateSession(string reason = "")
        {
            SetSession("InvalidationReason", reason);
            SetSession("InvalidatedAt", DateTime.UtcNow.ToString("o"));
            ClearSession();
        }

        public DateTime? GetSessionCreatedTime()
        {
            var sessionCreated = GetSession("SessionCreatedAt");
            if (!string.IsNullOrEmpty(sessionCreated) && DateTime.TryParse(sessionCreated, out DateTime createdAt))
            {
                return createdAt;
            }
            return null;
        }

        public TimeSpan? GetSessionAge()
        {
            var createdTime = GetSessionCreatedTime();
            if (createdTime.HasValue)
            {
                var singaporeTime = TimeZoneInfo.ConvertTimeBySystemTimeZoneId(DateTime.UtcNow, "Singapore Standard Time");
                return singaporeTime - createdTime.Value;
            }
            return null;
        }

        public void ForceLogout()
        {
            try
            {
                ClearSession();
                // Additional cleanup can be added here if needed
            }
            catch
            {
                // Ensure session is cleared even if there are errors
                try
                {
                    _httpContextAccessor.HttpContext?.Session.Clear();
                }
                catch
                {
                    // Last resort - ignore any errors
                }
            }
        }
    }
}
