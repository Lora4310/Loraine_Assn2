# ? Email-Based 2FA Implementation Guide

## ?? **MAJOR CHANGE: Authenticator App ? Email-Based 2FA**

### **What Changed:**

| Before (Authenticator) | After (Email) |
|------------------------|---------------|
| Google Authenticator app | Email with 6-digit code |
| QR code scanning | Check email inbox |
| TOTP (Time-based One-Time Password) | Random 6-digit code |
| Setup2FA page | No setup needed |
| Permanent setup | Code sent on each login |

---

## **How Email-Based 2FA Works**

### **Registration Flow:**
```
User registers ? Chooses "Enable 2FA" checkbox ? Account created with TwoFactorEnabled = true
(No setup required - email is already verified during registration)
```

### **Login Flow with 2FA:**
```
1. User enters email & password
2. reCAPTCHA validates
3. Password verified ?
4. System checks: TwoFactorEnabled? 
   ?? YES ?
      5. Generate random 6-digit code (e.g., "742519")
      6. Save code to database with 5-minute expiry
      7. Send code to user's email
      8. Show "Enter verification code" page
      9. User checks email
      10. User enters 6-digit code
      11. System verifies code:
          - Exists in database?
          - Not expired?
          - Not already used?
          - Matches entered code?
      12. All checks pass ? Login successful ?
```

---

## **Database Changes**

### **New Table: TwoFactorCodes**

```sql
CREATE TABLE TwoFactorCodes (
    Id INT PRIMARY KEY IDENTITY(1,1),
    UserId NVARCHAR(450) NOT NULL,
    Code NVARCHAR(6) NOT NULL,
    CreatedAt DATETIME2 NOT NULL,
    ExpiresAt DATETIME2 NOT NULL,
    IsUsed BIT NOT NULL DEFAULT 0,
    UsedAt DATETIME2 NULL,
    IPAddress NVARCHAR(50) NULL
);
```

**Purpose:** Store 2FA codes with expiry tracking

**Example Row:**
| Id | UserId | Code | CreatedAt | ExpiresAt | IsUsed | UsedAt | IPAddress |
|----|--------|------|-----------|-----------|--------|--------|-----------|
| 1 | abc123 | 742519 | 2024-01-15 10:00:00 | 2024-01-15 10:05:00 | 0 | NULL | 192.168.1.100 |

---

## **Configuration Required**

### **Step 1: Update appsettings.json**

Add email settings:

```json
"EmailSettings": {
  "SmtpServer": "smtp.gmail.com",
  "SmtpPort": 587,
  "FromEmail": "your-email@gmail.com",
  "FromPassword": "your-app-password",
  "FromName": "Ace Job Agency"
},
"AccountPolicies": {
  ...
  "TwoFactorCodeExpiryMinutes": 5
}
```

### **Step 2: Get Gmail App Password**

**For Gmail users:**

1. Go to: https://myaccount.google.com/security
2. Enable **2-Step Verification**
3. Go to: https://myaccount.google.com/apppasswords
4. Select app: "Mail"
5. Select device: "Windows Computer"
6. Click **Generate**
7. Copy the 16-character password (e.g., `abcd efgh ijkl mnop`)
8. Paste in `appsettings.json` as `FromPassword` (**remove spaces**)

**Example:**
```json
"FromEmail": "acejobagency@gmail.com",
"FromPassword": "abcdefghijklmnop"
```

### **Step 3: Create Database Migration**

```powershell
# Stop debugger first (Shift+F5)

# Add migration
Add-Migration AddTwoFactorCodesTable

# Update database
Update-Database
```

---

## **Testing Guide**

### **Test 1: Registration with 2FA**

```
1. Go to /Register
2. Fill all fields
3. ? CHECK: "Enable Two-Factor Authentication"
4. Submit
5. ? Success message: "Registration successful!"
```

### **Test 2: Login with 2FA - Full Flow**

```
1. Go to /Login
2. Enter email & password
3. Click "Login"
4. ? Should see: "A 6-digit verification code has been sent to [email]"
5. Check your email inbox
6. ? Should receive email with subject: "Your 2FA Verification Code"
7. ? Email should contain:
   - 6-digit code in large font
   - "Expires in 5 minutes"
   - Warning message
8. Enter the 6-digit code
9. Click "Verify Code"
10. ? Should login and redirect to /Home
```

### **Test 3: Login without 2FA**

```
1. Register user WITHOUT 2FA checkbox
2. Login with email & password
3. ? Should login directly (no code required)
```

### **Test 4: Expired Code**

```
1. Login with 2FA-enabled account
2. Receive email with code
3. Wait 6 minutes (code expires after 5 minutes)
4. Enter the code
5. ? Should see: "Verification code has expired. Please login again."
```

### **Test 5: Wrong Code**

```
1. Login with 2FA-enabled account
2. Receive code: 742519
3. Enter wrong code: 123456
4. ? Should see: "Invalid verification code. Please try again."
5. Enter correct code: 742519
6. ? Should login successfully
```

### **Test 6: Code Reuse Prevention**

```
1. Login with 2FA
2. Use code successfully
3. Logout
4. Login again
5. Try to use the same old code
6. ? Should NOT work (code marked as used)
```

---

## **Email Template**

Users will receive this email:

```
Subject: Your 2FA Verification Code - Ace Job Agency

Hello [User Name],

You have requested to login to your Ace Job Agency account.

Your verification code is:

??????????????????
?   7 4 2 5 1 9  ?
??????????????????

This code will expire in 5 minutes.

?? If you did not request this code, please ignore this 
email and contact support immediately.

For security reasons, never share this code with anyone.

---
© 2024 Ace Job Agency. All rights reserved.
This is an automated message. Please do not reply.
```

---

## **Security Features**

| Feature | Implementation |
|---------|----------------|
| **Code Expiry** | 5 minutes (configurable) |
| **One-Time Use** | Code marked as `IsUsed` after verification |
| **Rate Limiting** | Uses existing login attempt tracking |
| **IP Tracking** | Stores IP address with each code |
| **Audit Logging** | All 2FA events logged |
| **No Code Reuse** | Old codes cannot be reused |
| **Session Binding** | Code verification creates secure session |

---

## **Files Created/Modified**

### **New Files:**
1. `Services/EmailService.cs` - Email sending service
2. `Models/TwoFactorCode.cs` - 2FA code data model
3. `EMAIL_2FA_GUIDE.md` - This guide

### **Modified Files:**
1. `Data/ApplicationDbContext.cs` - Added TwoFactorCodes DbSet
2. `Program.cs` - Registered EmailService
3. `appsettings.json` - Added EmailSettings
4. `Pages/Login.cshtml.cs` - Email-based 2FA logic
5. `Pages/Login.cshtml` - Updated UI for email code entry
6. `Pages/Register.cshtml.cs` - Simplified (no setup needed)

### **Deleted Files:**
1. `Pages/Setup2FA.cshtml` - No longer needed
2. `Pages/Setup2FA.cshtml.cs` - No longer needed

---

## **Troubleshooting**

### **Problem: Email not sending**

**Check:**
1. SMTP settings correct in `appsettings.json`?
2. Using Gmail App Password (not regular password)?
3. 2-Step Verification enabled on Google account?
4. Firewall blocking port 587?

**Test email manually:**
```csharp
// In a test controller or page
var emailService = new EmailService(configuration, logger);
var sent = await emailService.SendEmailAsync(
    "test@example.com", 
    "Test", 
    "This is a test email"
);
```

### **Problem: "Code expired" immediately**

**Check:**
- Server time is correct?
- `TwoFactorCodeExpiryMinutes` in `appsettings.json`?
- Database `ExpiresAt` column has correct value?

**Query:**
```sql
SELECT Code, CreatedAt, ExpiresAt, GETDATE() AS ServerTime
FROM TwoFactorCodes
WHERE UserId = 'user-id'
ORDER BY CreatedAt DESC;
```

### **Problem: Code sent but not in database**

**Check:**
```sql
SELECT TOP 10 * FROM TwoFactorCodes
ORDER BY CreatedAt DESC;
```

If empty, check:
- DbContext SaveChanges() called?
- Any exceptions in logs?

### **Problem: Gmail blocking login**

**Solution:**
1. Go to: https://myaccount.google.com/lesssecureapps
2. Enable "Allow less secure apps" (temporary)
3. Or use App Password (recommended)

---

## **Comparison: Old vs New**

### **Old (Authenticator App):**
```
? User must install app
? User must scan QR code
? User must keep phone charged
? User loses access if phone lost
? Setup complexity
? Works offline
? No email dependency
```

### **New (Email-Based):**
```
? No app installation
? No QR code scanning
? Works on any device
? Can access email from anywhere
? Simple user experience
? Requires email access
? Email delay possible
```

---

## **Database Queries**

### **View all 2FA codes:**
```sql
SELECT 
    u.Email,
    tfc.Code,
    tfc.CreatedAt,
    tfc.ExpiresAt,
    tfc.IsUsed,
    tfc.UsedAt,
    tfc.IPAddress,
    CASE 
        WHEN tfc.IsUsed = 1 THEN 'Used'
        WHEN tfc.ExpiresAt < GETDATE() THEN 'Expired'
        ELSE 'Valid'
    END AS Status
FROM TwoFactorCodes tfc
JOIN AspNetUsers u ON tfc.UserId = u.Id
ORDER BY tfc.CreatedAt DESC;
```

### **Check active codes:**
```sql
SELECT * FROM TwoFactorCodes
WHERE IsUsed = 0 
  AND ExpiresAt > GETDATE()
ORDER BY CreatedAt DESC;
```

### **Clean up old codes (optional):**
```sql
-- Delete codes older than 24 hours
DELETE FROM TwoFactorCodes
WHERE CreatedAt < DATEADD(HOUR, -24, GETDATE());
```

---

## **Next Steps**

1. **Stop debugger** (Shift+F5)
2. **Update appsettings.json** with email settings
3. **Create migration:**
   ```powershell
   Add-Migration AddTwoFactorCodesTable
   Update-Database
   ```
4. **Restart application**
5. **Test registration with 2FA**
6. **Test login - check email for code**
7. **Verify code works**

---

## **Quick Reference**

| Action | Command/Location |
|--------|------------------|
| Configure Email | `appsettings.json` ? EmailSettings |
| Get Gmail App Password | https://myaccount.google.com/apppasswords |
| Create Migration | `Add-Migration AddTwoFactorCodesTable` |
| Apply Migration | `Update-Database` |
| Test Email | Register with 2FA, then login |
| View Codes | SQL: `SELECT * FROM TwoFactorCodes` |
| Check Logs | SQL: `SELECT * FROM AuditLogs WHERE Action LIKE '%2FA%'` |

---

**Email-based 2FA is now fully implemented!** ??

**Configure your email settings and test!** ??
