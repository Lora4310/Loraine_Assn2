# Testing Guide for Ace Job Agency Application

## Pre-Testing Setup

1. Ensure database is created and migrated
2. Configure reCAPTCHA keys in appsettings.json
3. Build and run the application

## Test Scenarios

### 1. Registration Testing (4%)

#### Test 1.1: Successful Registration
1. Navigate to `/Register`
2. Fill in all fields:
   - First Name: John
   - Last Name: Doe
   - Gender: Male
   - NRIC: S1234567A
   - Email: john.doe@example.com
   - Date of Birth: 1990-01-01
   - Resume: Upload a .pdf or .docx file
   - Who Am I: "I am a software developer with <script>alert('XSS')</script> passion"
   - Password: Test@Password123
   - Confirm Password: Test@Password123
3. Submit form
4. **Expected**: Success message displayed, data saved to database

#### Test 1.2: Duplicate Email Detection
1. Try to register with the same email again
2. **Expected**: Error message "An account with this email address already exists."

#### Test 1.3: Invalid File Upload
1. Try uploading a .txt or .exe file
2. **Expected**: Error message about file type

### 2. Password Security Testing (10%)

#### Test 2.1: Weak Password - Too Short
- Password: Test@123
- **Expected**: Error message about minimum 12 characters

#### Test 2.2: Weak Password - No Special Character
- Password: TestPassword123
- **Expected**: Error message about special character requirement

#### Test 2.3: Weak Password - No Uppercase
- Password: test@password123
- **Expected**: Error message about uppercase requirement

#### Test 2.4: Strong Password
- Password: Test@Password123
- **Expected**: Green badge showing "STRONG password!"

#### Test 2.5: Client-Side Validation
1. Type password in real-time
2. **Expected**: Live feedback showing what's missing

### 3. Data Encryption Testing (6%)

#### Test 3.1: NRIC Encryption
1. Register a user with NRIC: S1234567A
2. Check database (AspNetUsers table)
3. **Expected**: EncryptedNRIC field shows encrypted value (Base64 string)

#### Test 3.2: NRIC Decryption
1. Login with the registered account
2. Navigate to Home page
3. **Expected**: NRIC displayed as S1234567A (decrypted)

### 4. Session Management Testing (10%)

#### Test 4.1: Session Creation
1. Login successfully
2. Navigate to Home page
3. **Expected**: Session ID displayed

#### Test 4.2: Session Timeout (Manual)
1. Login and stay on Home page
2. Wait 15 minutes without any activity
3. Try to refresh or navigate
4. **Expected**: Redirected to login with timeout message

#### Test 4.3: Multiple Device Login Detection
1. Login from Browser A (e.g., Chrome)
2. Note the session ID
3. Login with same account from Browser B (e.g., Edge)
4. Go back to Browser A and try to navigate
5. **Expected**: Browser A session invalidated, forced to login

### 5. Login/Logout Testing (10%)

#### Test 5.1: Successful Login
1. Navigate to `/Login`
2. Enter registered email and password
3. **Expected**: Redirected to Home page

#### Test 5.2: Rate Limiting - Failed Attempts
1. Try to login with wrong password (1st attempt)
2. **Expected**: Error message "Invalid email or password. 2 attempt(s) remaining."
3. Try again with wrong password (2nd attempt)
4. **Expected**: "Invalid email or password. 1 attempt(s) remaining."
5. Try again with wrong password (3rd attempt)
6. **Expected**: Account locked message

#### Test 5.3: Auto Account Recovery
1. Wait 5 minutes after account lockout
2. Try to login with correct password
3. **Expected**: Login successful, account auto-unlocked

#### Test 5.4: Audit Logging
1. Login successfully
2. Navigate to Home page
3. Scroll to "Recent Activity Logs" section
4. **Expected**: See "Login Successful" entry with timestamp and IP

#### Test 5.5: Safe Logout
1. Click Logout button on Home page
2. Try to use browser back button
3. **Expected**: Redirected to Login page, session cleared

### 6. Google reCAPTCHA Testing (5%)

#### Test 6.1: Registration with reCAPTCHA
1. Open browser developer tools (F12)
2. Go to Network tab
3. Submit registration form
4. Look for reCAPTCHA token in request
5. **Expected**: Token submitted, validation passes

#### Test 6.2: Login with reCAPTCHA
1. Same as above for login page
2. **Expected**: reCAPTCHA validation successful

### 7. Input Validation Testing (15%)

#### Test 7.1: XSS Prevention
1. In "Who Am I" field, enter: `<script>alert('XSS')</script>`
2. Register and view on Home page
3. **Expected**: Script tags displayed as text, not executed

#### Test 7.2: SQL Injection Prevention
1. In email field, enter: `admin@test.com' OR '1'='1`
2. **Expected**: Treated as regular email, validation fails

#### Test 7.3: Email Validation
- Test: invalidemail.com
- **Expected**: Error message "Invalid email address"

#### Test 7.4: NRIC Format Validation
- Test: 1234567 (invalid format)
- **Expected**: Error message "Invalid NRIC format"
- Test: S1234567A (valid)
- **Expected**: Validation passes

#### Test 7.5: Date Validation
- Test: Future date of birth
- **Expected**: Error message "Invalid Date of Birth"
- Test: Age under 18
- **Expected**: Error message "You must be at least 18 years old"

#### Test 7.6: Special Characters in Who Am I
1. Enter: `Hello! @#$%^&*() <>&"' are allowed`
2. **Expected**: All special characters allowed and safely encoded

### 8. Error Handling Testing (5%)

#### Test 8.1: 404 Error Page
1. Navigate to `/NonExistentPage`
2. **Expected**: Custom 404 error page displayed

#### Test 8.2: 403 Forbidden
1. Navigate to `/Home` without logging in
2. **Expected**: Redirected to login or custom 403 page

#### Test 8.3: 401 Unauthorized
1. Try to access protected resource without auth
2. **Expected**: Custom 401 error page

### 9. Advanced Features Testing (10%)

#### Test 9.1: Password History
1. Login and change password to: NewPass@123456
2. Wait 5 minutes
3. Try to change password back to original: Test@Password123
4. **Expected**: Error "You cannot reuse any of your last 2 passwords"

#### Test 9.2: Minimum Password Age
1. Change password to: NewPass@123456
2. Immediately try to change password again
3. **Expected**: Error "You cannot change your password yet. Please wait X more minute(s)"

#### Test 9.3: Change Password Success
1. Wait 5 minutes after last password change
2. Change to a new password: AnotherPass@123
3. **Expected**: Success message, audit log created

#### Test 9.4: Password Age Enforcement (Manual - Long Test)
1. Set MaxPasswordAgeDays to 1 in appsettings.json
2. Wait 1 day
3. Login
4. **Expected**: Should prompt for password change (requires additional implementation)

## Database Verification Tests

### Check Encrypted Data
1. Open SQL Server Management Studio or Visual Studio SQL Server Object Explorer
2. Connect to (localdb)\mssqllocaldb
3. Open AceJobAgency database
4. Query AspNetUsers table:
   ```sql
   SELECT Email, EncryptedNRIC, FirstName, LastName FROM AspNetUsers
   ```
5. **Expected**: EncryptedNRIC shows Base64 encoded string

### Check Audit Logs
```sql
SELECT UserId, Action, Details, IPAddress, Timestamp 
FROM AuditLogs 
ORDER BY Timestamp DESC
```
**Expected**: See all user activities logged

### Check Password History
```sql
SELECT UserId, PasswordHash, CreatedAt 
FROM PasswordHistories 
ORDER BY CreatedAt DESC
```
**Expected**: See password hashes for each password change

## Security Penetration Testing

### Test CSRF Protection
1. Open browser developer tools
2. Try to submit a form without anti-forgery token
3. **Expected**: Request rejected

### Test Session Hijacking
1. Login and copy session cookie
2. Open incognito window
3. Try to manually add the session cookie
4. **Expected**: Should not work or be detected as multiple login

### Test File Upload Vulnerabilities
1. Rename a .exe file to .pdf
2. Try to upload
3. **Expected**: File validation should catch it

## Performance Testing

1. Register 100+ users
2. Check database performance
3. Test login speed
4. Check audit log query performance

## Browser Compatibility Testing

Test on:
- Chrome
- Edge
- Firefox
- Safari (if available)

## Test Checklist Summary

- [ ] Registration works with all fields
- [ ] Duplicate email detected
- [ ] Password complexity enforced (12 chars, upper, lower, number, special)
- [ ] NRIC encrypted in database
- [ ] NRIC decrypted on display
- [ ] Session timeout works (15 minutes)
- [ ] Multiple login detection works
- [ ] Rate limiting (3 failed attempts = lockout)
- [ ] Auto recovery after 5 minutes
- [ ] Audit logging works
- [ ] Safe logout clears session
- [ ] reCAPTCHA validates on registration
- [ ] reCAPTCHA validates on login
- [ ] XSS prevented
- [ ] SQL Injection prevented
- [ ] CSRF protection active
- [ ] Custom 404 page displays
- [ ] Custom error pages display
- [ ] Password history prevents reuse (2 passwords)
- [ ] Minimum password age (5 minutes)
- [ ] Change password works

## Notes

- For session timeout testing, you can reduce the timeout in Program.cs temporarily
- For password age testing, reduce the minutes in appsettings.json
- Always test with valid reCAPTCHA keys
- Check browser console for any JavaScript errors
