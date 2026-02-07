# Ace Job Agency - Membership Service

## Project Overview
This is a secure ASP.NET Core 8 Razor Pages web application implementing comprehensive security features for Ace Job Agency's membership service.

## Features Implemented

### 1. Registration (4%)
- Complete membership registration form with all required fields
- First Name, Last Name, Gender, NRIC, Email, Password, Date of Birth, Resume, Who Am I
- Duplicate email detection
- Successful data persistence to database

### 2. Strong Password Security (10%)
- Minimum 12 characters
- Requires lowercase, uppercase, numbers, and special characters
- Real-time password strength feedback
- Client-side and server-side validation

### 3. Data Security (6%)
- AES encryption for NRIC in database
- Password hashing using ASP.NET Core Identity
- Encrypted data decryption for display on homepage
- Secure data storage

### 4. Session Management (10%)
- Secure session creation upon login
- 15-minute session timeout
- Automatic redirect to login on timeout
- Multiple device/browser login detection
- Session validation on each request

### 5. Login/Logout (10%)
- Email-based authentication
- Rate limiting: Account lockout after 3 failed attempts
- 5-minute automatic account recovery
- Audit logging of all user activities
- Safe logout with session clearing
- Homepage displays user information including encrypted/decrypted data

### 6. Google reCAPTCHA v3 (5%)
- Integrated on both registration and login pages
- Score-based validation
- Bot protection

### 7. Input Validation (15%)
- Prevention of SQL Injection, XSS, and CSRF attacks
- Input sanitization and encoding
- Client-side and server-side validation
- Proper email, NRIC, date validation
- File upload validation (only .pdf and .docx)
- Special characters allowed in "Who Am I" field

### 8. Custom Error Handling (5%)
- Custom error pages for 404, 403, 500, 401
- Graceful error handling
- User-friendly error messages

### 9. Advanced Features (10%)
- Automatic account recovery after lockout period
- Password history (prevents reuse of last 2 passwords)
- Change password functionality
- Minimum password age (5 minutes)
- Maximum password age (90 days)
- Comprehensive audit logging

## Setup Instructions

### Prerequisites
- Visual Studio 2022 or later
- .NET 8 SDK
- SQL Server (LocalDB is sufficient)

### Installation Steps

1. **Restore NuGet Packages**
   ```
   dotnet restore
   ```

2. **Update Database Connection String** (if needed)
   Edit `appsettings.json` and update the connection string:
   ```json
   "ConnectionStrings": {
     "DefaultConnection": "Server=(localdb)\\mssqllocaldb;Database=AceJobAgency;Trusted_Connection=True;MultipleActiveResultSets=true"
   }
   ```

3. **Configure reCAPTCHA**
   - Visit https://www.google.com/recaptcha/admin
   - Register your site for reCAPTCHA v3
   - Update `appsettings.json` with your keys:
   ```json
   "RecaptchaSettings": {
     "SiteKey": "your-site-key",
     "SecretKey": "your-secret-key"
   }
   ```

4. **Update Encryption Keys** (Important for production!)
   Edit `appsettings.json`:
   ```json
   "Encryption": {
     "Key": "your-32-character-encryption-key",
     "IV": "your-16-char-iv"
   }
   ```

5. **Create Database**
   Open Package Manager Console and run:
   ```
   Add-Migration InitialCreate
   Update-Database
   ```

6. **Run the Application**
   ```
   dotnet run
   ```

## Configuration

### Account Policies
You can customize account policies in `appsettings.json`:

```json
"AccountPolicies": {
  "MaxLoginAttempts": 3,
  "AccountLockoutMinutes": 5,
  "PasswordHistoryCount": 2,
  "MinPasswordAgeMinutes": 5,
  "MaxPasswordAgeDays": 90,
  "SessionTimeoutMinutes": 15
}
```

## Security Features Summary

? **Registration**: All required fields with validation
? **Password Complexity**: 12+ chars with uppercase, lowercase, numbers, special chars
? **Encryption**: NRIC encrypted in database using AES
? **Session Management**: Secure sessions with timeout and multi-device detection
? **Rate Limiting**: Account lockout after 3 failed attempts
? **Audit Logging**: All user activities tracked
? **reCAPTCHA v3**: Bot protection on login and registration
? **Input Validation**: XSS, CSRF, SQL Injection prevention
? **Error Handling**: Custom error pages (404, 403, 500, etc.)
? **Password Policies**: History, minimum/maximum age
? **Auto Recovery**: Account auto-unlocks after lockout period

## Testing

1. **Registration**
   - Navigate to `/Register`
   - Fill in all required fields
   - Upload a resume (.pdf or .docx)
   - Password must meet complexity requirements

2. **Login**
   - Navigate to `/Login`
   - Use registered email and password
   - Test rate limiting by entering wrong password 3 times

3. **Session Management**
   - Login and wait 15 minutes - session should timeout
   - Login from two different browsers - previous session terminated

4. **Password Change**
   - Navigate to `/ChangePassword`
   - Test password history (can't reuse last 2 passwords)
   - Test minimum age (can't change within 5 minutes)

## Project Structure

```
Loraine_Assn2/
??? Data/
?   ??? ApplicationDbContext.cs
??? Models/
?   ??? ApplicationUser.cs
?   ??? AuditLog.cs
?   ??? PasswordHistory.cs
??? Services/
?   ??? EncryptionService.cs
?   ??? AuditService.cs
?   ??? PasswordValidationService.cs
?   ??? SessionService.cs
??? Pages/
?   ??? Register.cshtml/cs
?   ??? Login.cshtml/cs
?   ??? Home.cshtml/cs
?   ??? ChangePassword.cshtml/cs
?   ??? ErrorStatus.cshtml/cs
?   ??? Shared/
?       ??? _Layout.cshtml
??? wwwroot/
    ??? uploads/
        ??? resumes/
```

## Database Tables

- **AspNetUsers**: User accounts with encrypted NRIC
- **AuditLogs**: User activity logs
- **PasswordHistories**: Password history for reuse prevention
- **AspNetRoles, AspNetUserRoles, etc.**: Identity framework tables

## Notes

- All passwords are hashed using ASP.NET Core Identity
- NRIC is encrypted using AES-256
- Sessions are stored in memory (use Redis for production)
- Resume files are stored in wwwroot/uploads/resumes
- All user inputs are sanitized and validated
- CSRF tokens are automatically handled by Razor Pages

## Support

For issues or questions, please refer to the assignment requirements or contact your instructor.
