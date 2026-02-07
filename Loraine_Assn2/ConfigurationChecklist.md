# Pre-Deployment Configuration Checklist

## Critical Configuration Steps Before Running the Application

### 1. Database Setup ?

#### Step 1: Verify SQL Server LocalDB is installed
```bash
sqllocaldb info
```
If not installed, install SQL Server Express with LocalDB.

#### Step 2: Create the database
Open Package Manager Console in Visual Studio:
```powershell
Add-Migration InitialCreate
Update-Database
```

Or using .NET CLI:
```bash
dotnet ef migrations add InitialCreate
dotnet ef database update
```

### 2. Google reCAPTCHA Setup ?

#### Step 1: Register your site
1. Go to https://www.google.com/recaptcha/admin/create
2. Choose reCAPTCHA v3
3. Add your domain (for localhost use: localhost or 127.0.0.1)
4. Accept terms and submit

#### Step 2: Update appsettings.json
Replace the placeholder values:
```json
"RecaptchaSettings": {
  "SiteKey": "YOUR_ACTUAL_SITE_KEY",
  "SecretKey": "YOUR_ACTUAL_SECRET_KEY"
}
```

**Important**: Without valid reCAPTCHA keys, registration and login will fail!

### 3. Encryption Keys Configuration ?

For production, generate strong encryption keys:

#### Option 1: Use PowerShell to generate random keys
```powershell
# Generate 32-character key for AES-256
-join ((65..90) + (97..122) + (48..57) | Get-Random -Count 32 | % {[char]$_})

# Generate 16-character IV
-join ((65..90) + (97..122) + (48..57) | Get-Random -Count 16 | % {[char]$_})
```

#### Option 2: Use online generator
Visit: https://www.random.org/strings/

Update in appsettings.json:
```json
"Encryption": {
  "Key": "YOUR_32_CHARACTER_KEY_HERE",
  "IV": "YOUR_16_CHAR_IV"
}
```

### 4. Connection String ?

Verify the connection string matches your SQL Server setup:

#### For LocalDB (default):
```json
"DefaultConnection": "Server=(localdb)\\mssqllocaldb;Database=AceJobAgency;Trusted_Connection=True;MultipleActiveResultSets=true"
```

#### For SQL Server Express:
```json
"DefaultConnection": "Server=localhost\\SQLEXPRESS;Database=AceJobAgency;Trusted_Connection=True;MultipleActiveResultSets=true"
```

#### For Azure SQL or Remote Server:
```json
"DefaultConnection": "Server=your-server.database.windows.net;Database=AceJobAgency;User Id=your-username;Password=your-password;Encrypt=True;"
```

### 5. Create Upload Directories ?

The application will auto-create these, but you can create manually:
```
wwwroot/
  ??? uploads/
      ??? resumes/
```

### 6. Account Policies (Optional Customization) ?

Review and adjust if needed in appsettings.json:
```json
"AccountPolicies": {
  "MaxLoginAttempts": 3,           // Failed login attempts before lockout
  "AccountLockoutMinutes": 5,      // Duration of account lockout
  "PasswordHistoryCount": 2,       // Number of previous passwords to remember
  "MinPasswordAgeMinutes": 5,      // Minimum time before password can be changed again
  "MaxPasswordAgeDays": 90,        // Maximum password age before forced change
  "SessionTimeoutMinutes": 15      // Session inactivity timeout
}
```

### 7. Verify NuGet Packages ?

Ensure all packages are restored:
```bash
dotnet restore
```

Required packages:
- Microsoft.EntityFrameworkCore.SqlServer (8.0.0)
- Microsoft.EntityFrameworkCore.Tools (8.0.0)
- Microsoft.AspNetCore.Identity.EntityFrameworkCore (8.0.0)
- reCAPTCHA.AspNetCore (3.0.10)

### 8. Build and Test ?

```bash
dotnet build
```

If successful:
```bash
dotnet run
```

Navigate to: https://localhost:5001 (or the port shown in console)

## Quick Start Commands

```bash
# 1. Restore packages
dotnet restore

# 2. Build project
dotnet build

# 3. Create database (if not exists)
dotnet ef migrations add InitialCreate
dotnet ef database update

# 4. Run application
dotnet run
```

## Troubleshooting

### Issue: Migration Error
**Solution**: Delete Migrations folder and run `Add-Migration InitialCreate` again

### Issue: Database Connection Failed
**Solution**: 
1. Verify SQL Server is running: `sqllocaldb start mssqllocaldb`
2. Check connection string in appsettings.json

### Issue: reCAPTCHA Validation Failed
**Solution**: 
1. Verify you have valid Site Key and Secret Key
2. Ensure keys are for reCAPTCHA v3
3. Check that localhost is added to allowed domains

### Issue: File Upload Error
**Solution**: 
1. Ensure wwwroot/uploads/resumes directory exists
2. Check file permissions
3. Verify file size is under 5MB

### Issue: Session Not Working
**Solution**:
1. Ensure cookies are enabled in browser
2. Check that app is running on HTTPS
3. Clear browser cookies and try again

## Security Checklist Before Production

- [ ] Change encryption keys from defaults
- [ ] Use strong, unique encryption keys
- [ ] Configure proper reCAPTCHA keys
- [ ] Use secure connection string (not in source control)
- [ ] Enable HTTPS only
- [ ] Configure proper CORS policies
- [ ] Set up proper logging
- [ ] Configure email service for password reset
- [ ] Use distributed cache (Redis) instead of memory cache
- [ ] Enable rate limiting at application level
- [ ] Configure proper error logging
- [ ] Set up database backups
- [ ] Review and harden account policies

## Configuration Files Summary

### appsettings.json (Development)
Contains all configuration including:
- Connection strings
- Encryption keys
- reCAPTCHA settings
- Account policies

### appsettings.Production.json (Create for Production)
Should contain production-specific settings with secrets stored in:
- Azure Key Vault
- Environment Variables
- Secret Manager

Example:
```json
{
  "ConnectionStrings": {
    "DefaultConnection": "from-environment-variable"
  },
  "Encryption": {
    "Key": "from-azure-key-vault",
    "IV": "from-azure-key-vault"
  }
}
```

## Final Verification

Before submitting/deploying, verify:

1. ? Application builds without errors
2. ? Database migrations applied successfully
3. ? Can register a new user
4. ? Can login with registered user
5. ? Session management works
6. ? Password complexity enforced
7. ? NRIC is encrypted in database
8. ? File upload works
9. ? reCAPTCHA validation works
10. ? Custom error pages display
11. ? Audit logs are created
12. ? Password change works
13. ? Account lockout works
14. ? All security features functional

## Need Help?

Refer to:
- README.md - Project overview and features
- TestingGuide.md - Comprehensive testing scenarios
- DatabaseSetup.md - Database migration commands

Good luck with your assignment! ??
