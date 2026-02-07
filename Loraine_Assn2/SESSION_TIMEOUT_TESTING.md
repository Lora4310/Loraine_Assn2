# ?? Session Timeout Testing Guide - Singapore (5 Minutes)

## ?? **How to Test Session Timeout**

### **? Prerequisites:**
1. Build and run the application
2. Register or login to any account
3. Navigate to the Dashboard (Home page)

---

## ?? **Test Scenarios**

### **Test 1: Normal Session Timeout (5 Minutes)**

1. **Login** to the application
2. **Stay on Dashboard** without any mouse/keyboard activity
3. **Wait 4 minutes** - You should see: 
   ```
"Your session will expire in 1 minute due to inactivity. Click OK to stay logged in."
   ```
4. **Click Cancel** or **Wait 1 more minute**
5. **Expected Result:** 
   ```
   "Your session has expired after 5 minutes of inactivity. You will be redirected to the login page."
   ```
6. **Should redirect to:** `/Login?timeout=true&tz=Singapore`
7. **Login page should show:**
   ```
   "Your session has expired after 5 minutes of inactivity (Singapore time). Please login again."
   ```

### **Test 2: Session Extension (User Activity)**

1. **Login** to the application
2. **Wait 4 minutes** without activity
3. **See warning:** "Session will expire in 1 minute..."
4. **Click OK** to extend session
5. **Expected Result:** Session should reset and continue working
6. **Wait another 4 minutes** to test again

### **Test 3: Multiple Login Detection**

1. **Login** on Browser 1 (Chrome)
2. **Login** with same account on Browser 2 (Firefox)
3. **Expected Result in Browser 1:**
   ```
   "Your account has been logged in from another device/browser. You will be redirected to the login page."
   ```
4. **Browser 1 should redirect to login page**
5. **Browser 2 should continue working normally**

### **Test 4: Server-Side Session Validation**

1. **Login** to the application
2. **Open browser Developer Tools (F12)**
3. **Go to Network tab**
4. **Wait 2+ minutes** and observe network requests
5. **Should see periodic calls to:** `/api/session/validate`
6. **Response should be:** `{"valid":true,"sessionAge":X.X,"timeZone":"Singapore"}`

### **Test 5: Manual Session Expiry (Quick Test)**

**For faster testing, temporarily change timeout to 1 minute:**

1. **Edit `appsettings.json`:**
   ```json
   "AccountPolicies": {
     "SessionTimeoutMinutes": 1,  // Change from 5 to 1
   }
   ```

2. **Restart application**
3. **Login and wait 1 minute**
4. **Should timeout after 1 minute instead of 5**
5. **Change back to 5 minutes when done testing**

---

## ?? **Debugging Session Issues**

### **Check Browser Console:**
```javascript
// Open Developer Tools (F12) -> Console
// Should see:
"Session Monitor initialized - 5 minute timeout (Singapore)"

// Check session ID:
window.userSessionId  // Should show session ID

// Check timeout setting:
window.sessionTimeout  // Should show 5
```

### **Check Network Requests:**
1. **F12 -> Network tab**
2. **Look for these API calls:**
   - `/api/session/update-activity` (every ~10 activities)
   - `/api/session/validate` (every 2 minutes)
3. **Check responses for errors**

### **Check Server Logs:**
- Audit logs in database should show:
  - "Session Expired" when 5 minutes reached
  - "Multiple Login Detected" when same account logs in elsewhere
  - "Login Successful" with Singapore timezone

---

## ?? **Expected Behavior Summary**

| Time | Client Action | Expected Result |
|------|---------------|-----------------|
| 0 min | Login successful | Session created, timer starts |
| 2 min | Auto background check | `/api/session/validate` ? `valid: true` |
| 4 min | No user activity | Warning: "Session will expire in 1 minute" |
| 4:30 min | User clicks OK | Session reset, timer restarts |
| 5 min | No user activity | Auto-logout, redirect to login |
| Any time | New login elsewhere | Force logout: "Logged in from another device" |

---

## ??? **Troubleshooting**

### **If Session Doesn't Timeout:**
1. Check `appsettings.json` has `"SessionTimeoutMinutes": 5`
2. Check browser console for JavaScript errors
3. Verify `session-monitor.js` is loading
4. Check if `window.userSessionId` is set

### **If Warning Doesn't Appear:**
1. Ensure no mouse/keyboard activity for 4 minutes
2. Check browser console for errors
3. Verify `showSessionWarning()` function exists

### **If Redirect Doesn't Work:**
1. Check `logout()` function in JavaScript
2. Verify URL: should be `/Login?timeout=true&tz=Singapore`
3. Check Login page handles timeout parameter

### **If Multiple Login Detection Fails:**
1. Use different browsers (Chrome vs Firefox)
2. Check `/api/session/validate` endpoint responses
3. Verify database `CurrentSessionId` updates on login

---

## ?? **Quick Test (1 Minute Timeout)**

For faster testing, create `appsettings.Testing.json`:

```json
{
  "AccountPolicies": {
    "SessionTimeoutMinutes": 1,
    "TwoFactorCodeExpiryMinutes": 1
  }
}
```

Run with testing environment:
```bash
dotnet run --environment Testing
```

---

## ?? **Success Criteria**

? **Session timeout works:**
- 5-minute inactivity ? logout
- Warning at 4 minutes
- User can extend session
- Redirect to login with timeout message

? **Multiple login detection works:**
- New login invalidates old session
- Old session gets "logged in elsewhere" message
- Immediate redirect to login

? **Singapore timezone respected:**
- All session times in Singapore timezone
- Proper timeout calculation
- Timezone shown in messages

? **API endpoints working:**
- `/api/session/validate` returns correct status
- `/api/session/update-activity` extends session
- Proper error handling

---

## ?? **After Testing**

Remember to:
1. **Change timeout back to 5 minutes** if you modified it
2. **Restart the application** to apply changes
3. **Test with real 5-minute timeout** for final verification

**Your session management should now work perfectly!** ??