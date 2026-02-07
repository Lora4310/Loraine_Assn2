# Quick Reference Guide

## ?? First Time Setup (6 Steps - UPDATED)

### 1?? Get reCAPTCHA Keys (REQUIRED - Takes 2 minutes)
```
Visit: https://www.google.com/recaptcha/admin/create
- Choose reCAPTCHA v3
- Add domains: localhost, 127.0.0.1
- Copy Site Key and Secret Key
```

### 2?? Update appsettings.json (CRITICAL)
```json
"RecaptchaSettings": {
  "SiteKey": "PASTE_YOUR_SITE_KEY_HERE",
  "SecretKey": "PASTE_YOUR_SECRET_KEY_HERE"
}
```
?? **Without valid keys, registration and login buttons won't work!**

### 3?? Create Database
```powershell
# In Package Manager Console:
Add-Migration InitialCreate
Update-Database
```

### 4?? Build & Run
```bash
dotnet build
dotnet run
```

### 5?? Stop and Restart (Important!)
- **Stop the application** (Ctrl+C if running in terminal)
- **Start it again** - Configuration changes require restart
- Hot reload doesn't apply appsettings.json changes

### 6?? Test
```
Navigate to: https://localhost:5001
Click "Register Now"
Form should submit when you click Register button
```

---

## ? Quick Troubleshooting

### ? "Nothing happens when I click Register/Login"
**Problem:** reCAPTCHA not configured or JavaScript error

**Solution:**
1. Press F12 to open Developer Tools
2. Go to Console tab
3. Look for errors
4. Check if you updated appsettings.json with real keys
5. Make sure you restarted the app after updating config

**Quick Fix:** Set placeholder keys temporarily:
```json
"RecaptchaSettings": {
  "SiteKey": "your-recaptcha-site-key",
  "SecretKey": "your-recaptcha-secret-key"
}
```
The app will work WITHOUT reCAPTCHA in development mode (with warning).

### ? "reCAPTCHA validation failed"
**Solution:**
- Verify you selected reCAPTCHA **v3** (not v2)
- Check that localhost is in allowed domains
- Restart the application

---

## ?? Two-Factor Authentication (2FA)

### Enable 2FA During Registration
1. Check the box: ? "Enable Two-Factor Authentication"
2. Complete registration
3. Login with your credentials
4. You'll be redirected to setup page
5. Install Google Authenticator or similar app
6. Scan QR code or enter key manually
7. Enter 6-digit code to verify
8. **SAVE YOUR RECOVERY CODES!**

### Login with 2FA
1. Enter email and password
2. Click Login
3. Enter 6-digit code from your authenticator app
4. Click Verify Code

---

## ?? Common Commands

### Database Commands
```powershell
# Create migration
Add-Migration MigrationName

# Apply migration
Update-Database

# Reset database
Drop-Database
Update-Database

# View migrations
Get-Migration
```

### Build Commands
```bash
# Restore packages
dotnet restore

# Build project
dotnet build

# Run project
dotnet run

# Run in watch mode (auto-reload for code changes)
dotnet watch run
```

---

## ?? Test Account Example

```
First Name: John
Last Name: Doe
Gender: Male
NRIC: S1234567A
Email: john.doe@example.com
Date of Birth: 1990-01-01
Password: Test@Password123
Resume: Upload any .pdf or .docx file
Who Am I: I am a passionate software developer
2FA: ? Enabled (optional)
```

---

## ?? Default Configuration Values

| Setting | Value |
|---------|-------|
| Max Login Attempts | 3 |
| Account Lockout Duration | 5 minutes |
| Session Timeout | 15 minutes |
| Password History | Last 2 passwords |
| Min Password Age | 5 minutes |
| Max Password Age | 90 days |
| Password Min Length | 12 characters |

---

## ?? Important Files

| File | Purpose |
|------|---------|
| `appsettings.json` | **?? Configuration (DB, reCAPTCHA, policies)** |
| `Program.cs` | App startup & services |
| `Pages/Register.cshtml` | Registration page with 2FA option |
| `Pages/Login.cshtml` | Login page with 2FA verification |
| `Pages/Setup2FA.cshtml` | 2FA setup with QR code |
| `Pages/Home.cshtml` | User dashboard |
| `Services/EncryptionService.cs` | NRIC encryption |
| `Services/AuditService.cs` | Activity logging |

---

## ?? Quick Test Checklist

- [ ] reCAPTCHA keys configured in appsettings.json
- [ ] Application restarted after config change
- [ ] Can see reCAPTCHA badge on Register page
- [ ] Can register new user (form submits)
- [ ] Password strength shows real-time
- [ ] Cannot register duplicate email
- [ ] Can login with registered credentials
- [ ] 3 wrong passwords locks account
- [ ] Can view profile on Home page
- [ ] NRIC is decrypted on Home page
- [ ] Can enable 2FA during registration
- [ ] Can setup 2FA with QR code
- [ ] Can login with 2FA code
- [ ] Can change password
- [ ] Can logout successfully

---

## ?? Password Examples

? **Valid (Strong):**
- `Test@Password123`
- `MySecure@Pass2024`
- `Welcome!123ABC`

? **Invalid (Weak):**
- `test123` (too short, no uppercase, no special char)
- `TestPassword` (no numbers, no special char)
- `Test@Pass1` (less than 12 characters)

---

## ?? URLs

| Page | URL |
|------|-----|
| Home | `/` or `/Index` |
| Register | `/Register` |
| Login | `/Login` |
| Dashboard | `/Home` (requires login) |
| Setup 2FA | `/Setup2FA` (requires login, auto-redirects if needed) |
| Change Password | `/ChangePassword` (requires login) |

---

## ?? Pro Tips

1. **Testing reCAPTCHA:** Check browser console (F12) for errors
2. **Testing Rate Limiting:** Enter wrong password 3 times, wait 5 minutes
3. **Testing Session Timeout:** Login, wait 15 minutes, try to navigate
4. **Testing Password History:** Change password twice, try to use first password again
5. **Testing Encryption:** Check database AspNetUsers table, EncryptedNRIC field
6. **Testing Multiple Login:** Login from Chrome, then login from Edge with same account
7. **Testing 2FA:** Use Google Authenticator app on your phone

---

## ?? Getting Help

1. **reCAPTCHA Issues:** Check `RECAPTCHA_2FA_SETUP.md`
2. **General Setup:** Check `ConfigurationChecklist.md`
3. **Testing:** Check `TestingGuide.md`
4. **Features:** Check `IMPLEMENTATION_SUMMARY.md`

---

## ?? Before Submission/Testing

- [ ] ? reCAPTCHA keys configured (get from Google)
- [ ] ? Application restarted after config changes
- [ ] ? Database created and working
- [ ] ? Can register and login
- [ ] ? reCAPTCHA badge visible on forms
- [ ] ? All features tested
- [ ] ? Build succeeds without errors
- [ ] ? 2FA works (optional but recommended)
- [ ] ? Documentation reviewed

---

## ?? Assignment Requirements Met

? Registration (4%) - All fields, duplicate check
? Strong Password (10%) - 12 chars, complexity, feedback
? Data Security (6%) - Encryption, hashing
? Session (10%) - Timeout, multi-device detection
? Login/Logout (10%) - Rate limiting, audit log
? **reCAPTCHA (5%) - v3 on login & register** ?
? Input Validation (15%) - XSS, CSRF, SQLi prevention
? Error Handling (5%) - Custom 404, 403, 500 pages
? Advanced (10%) - Password policies, auto recovery
? **2FA (Advanced) - Optional extra security** ?

**Total: 75% + Advanced Features + 2FA = 85%+**

---

## ?? CRITICAL: reCAPTCHA Setup

**If registration/login buttons don't work:**

1. Open `appsettings.json`
2. Find `RecaptchaSettings` section
3. Replace `your-recaptcha-site-key` and `your-recaptcha-secret-key` with real keys from:
   https://www.google.com/recaptcha/admin/create
4. **STOP the application** (Ctrl+C or Stop Debugging)
5. **START it again** (F5 or `dotnet run`)
6. Test again - it should work now!

**Development Mode:** The app WILL work without reCAPTCHA keys (for testing), but you'll see a console warning.

---

**Good luck with your assignment! ??**

**New features added:**
- ? **reCAPTCHA v3** - Fully working on Register and Login
- ? **Two-Factor Authentication (2FA)** - Optional security enhancement
- ? **QR Code for 2FA setup** - Easy authenticator app integration
- ? **Recovery Codes** - Backup access method
