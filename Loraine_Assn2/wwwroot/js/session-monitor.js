// Session Timeout Handler - Singapore Timezone (5 minutes)
// Track user activity and handle session timeout - FORCE LOGOUT (NO CONFIRMATION)

let lastActivity = new Date().getTime();
const sessionTimeout = 5 * 60 * 1000; // 5 minutes in milliseconds (Singapore setting)
const warningTime = 4 * 60 * 1000; // Show warning at 4 minutes
let warningShown = false;
let sessionWarningTimeout;

// Track user activity events
document.addEventListener('mousemove', updateActivity);
document.addEventListener('keypress', updateActivity);
document.addEventListener('click', updateActivity);
document.addEventListener('scroll', updateActivity);
document.addEventListener('touchstart', updateActivity);

function updateActivity() {
    lastActivity = new Date().getTime();
    warningShown = false;
    
    // Clear any existing warning timeout
    if (sessionWarningTimeout) {
      clearTimeout(sessionWarningTimeout);
    }
    
    // Update server-side activity (optional - reduces server calls)
    if (Math.random() < 0.1) { // Only 10% of activities update server
        fetch('/api/session/update-activity', {
method: 'POST',
  headers: {
          'Content-Type': 'application/json',
  }
        }).catch(() => {
    // Ignore errors - session will still timeout client-side
  });
    }
}

function showSessionWarning() {
    if (!warningShown) {
        warningShown = true;
  
    // Show non-blocking warning (user can see but cannot prevent logout)
     const warningDiv = document.createElement('div');
        warningDiv.id = 'sessionWarning';
        warningDiv.style.cssText = `
            position: fixed;
        top: 20px;
   right: 20px;
            background: #ff6b35;
  color: white;
         padding: 15px 20px;
            border-radius: 8px;
     box-shadow: 0 4px 12px rgba(0,0,0,0.3);
            z-index: 10000;
     font-family: 'Inter', sans-serif;
      font-size: 14px;
   max-width: 300px;
 `;
        warningDiv.innerHTML = `
            <strong>?? Session Expiring</strong><br>
     You will be automatically logged out in 1 minute due to inactivity.
        `;
      document.body.appendChild(warningDiv);
        
        // Remove warning after 5 seconds
        setTimeout(() => {
     const warning = document.getElementById('sessionWarning');
       if (warning) {
    warning.remove();
   }
        }, 5000);
    }
}

function forceLogout() {
    // Clear local session data
    sessionStorage.clear();
    localStorage.removeItem('userSession');
    
    // Show brief notification before redirect
    const logoutDiv = document.createElement('div');
    logoutDiv.style.cssText = `
        position: fixed;
      top: 0;
      left: 0;
   width: 100%;
        height: 100%;
        background: rgba(0,0,0,0.8);
        color: white;
        display: flex;
     align-items: center;
        justify-content: center;
        z-index: 99999;
     font-family: 'Inter', sans-serif;
      font-size: 18px;
        text-align: center;
    `;
    logoutDiv.innerHTML = `
    <div>
   <div style="margin-bottom: 20px; font-size: 48px;">??</div>
            <div><strong>Session Expired</strong></div>
            <div>You have been logged out due to 5 minutes of inactivity.</div>
   <div style="margin-top: 10px; font-size: 14px; opacity: 0.8;">Redirecting to login page...</div>
        </div>
    `;
    document.body.appendChild(logoutDiv);
    
    // Force redirect after 2 seconds (no user interaction needed)
    setTimeout(() => {
        window.location.href = '/Login?timeout=true&tz=Singapore';
    }, 2000);
}

// Enhanced session timeout checker - FORCE LOGOUT
function checkSessionTimeout() {
    const currentTime = new Date().getTime();
    const timeSinceLastActivity = currentTime - lastActivity;

    if (timeSinceLastActivity > sessionTimeout) {
     // Session expired - FORCE LOGOUT IMMEDIATELY
     forceLogout();
    } else if (timeSinceLastActivity > warningTime && !warningShown) {
        // Show warning (non-blocking)
        showSessionWarning();
    }
}

// Check session status every 15 seconds (more frequent for aggressive timeout)
setInterval(checkSessionTimeout, 15000);

// Handle browser tab visibility change (user switches tabs)
document.addEventListener('visibilitychange', function() {
    if (document.visibilityState === 'visible') {
        // Tab became visible - check session immediately
   checkSessionTimeout();
    }
});

// Handle page unload/beforeunload for cleanup
window.addEventListener('beforeunload', function() {
    // Clear any pending timeouts
    if (sessionWarningTimeout) {
        clearTimeout(sessionWarningTimeout);
 }
});

// Detect multiple login sessions (check every 90 seconds - more frequent)
let currentSessionId = sessionStorage.getItem('sessionId');

function checkMultipleLogins() {
    if (currentSessionId) {
     fetch('/api/session/validate', {
   method: 'POST',
            headers: {
         'Content-Type': 'application/json',
            },
   body: JSON.stringify({ sessionId: currentSessionId })
 })
        .then(response => response.json())
        .then(data => {
          if (!data.valid) {
     // FORCE LOGOUT for multiple login detection
   const logoutDiv = document.createElement('div');
      logoutDiv.style.cssText = `
           position: fixed;
top: 0;
        left: 0;
           width: 100%;
         height: 100%;
          background: rgba(220, 38, 38, 0.9);
        color: white;
    display: flex;
    align-items: center;
            justify-content: center;
        z-index: 99999;
  font-family: 'Inter', sans-serif;
  font-size: 18px;
   text-align: center;
`;
       logoutDiv.innerHTML = `
         <div>
     <div style="margin-bottom: 20px; font-size: 48px;">??</div>
      <div><strong>Multiple Login Detected</strong></div>
             <div>Your account has been logged in from another device/browser.</div>
         <div style="margin-top: 10px; font-size: 14px; opacity: 0.8;">Redirecting to login page...</div>
     </div>
    `;
        document.body.appendChild(logoutDiv);
                
    // Force redirect after 3 seconds
setTimeout(() => {
      window.location.href = '/Login';
                }, 3000);
      }
        })
        .catch(() => {
            // Network error - will be caught by session timeout
    });
    }
}

// Check for multiple logins every 90 seconds (more aggressive)
setInterval(checkMultipleLogins, 90000);

// Store session ID when page loads
document.addEventListener('DOMContentLoaded', function() {
    // Get session ID from server if authenticated
    if (window.userSessionId) {
        currentSessionId = window.userSessionId;
        sessionStorage.setItem('sessionId', currentSessionId);
    }
});

// Force logout if page becomes inactive for too long
let pageHidden = false;
let hiddenStartTime = 0;

document.addEventListener('visibilitychange', function() {
    if (document.hidden) {
        pageHidden = true;
        hiddenStartTime = new Date().getTime();
    } else {
      if (pageHidden) {
            const hiddenDuration = new Date().getTime() - hiddenStartTime;
        // If page was hidden for more than 5 minutes, check session immediately
        if (hiddenDuration > sessionTimeout) {
      checkSessionTimeout();
}
        }
        pageHidden = false;
    }
});

console.log('Session Monitor initialized - 5 minute FORCE timeout (Singapore) - NO USER CONFIRMATION');
