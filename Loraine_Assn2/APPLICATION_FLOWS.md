# Application Flow Diagrams

## ?? Registration Flow

```
User visits /Register
    ?
Fills registration form
    ?
Submits form (with reCAPTCHA)
    ?
reCAPTCHA Validation
    ?? FAIL ? Show error, reload form
    ?? PASS ? Continue
        ?
    Client-side validation
        ?? FAIL ? Show errors inline
        ?? PASS ? Submit to server
            ?
        Server-side validation
            ?? Password strength check
            ?? Email format check
            ?? NRIC format check
            ?? Age validation (18+)
            ?? File type validation
            ?? File size validation
                ?? FAIL ? Show error, return form
                ?? PASS ? Continue
                    ?
                Check for duplicate email
                    ?? EXISTS ? Show error
                    ?? NOT EXISTS ? Continue
                        ?
                    Encrypt NRIC (AES-256)
                        ?
                    Encode "Who Am I" (HTML)
                        ?
                    Save resume file
                        ?
                    Hash password (Identity)
                        ?
                    Save to database
                        ?
                    SUCCESS ? Show success message
```

---

## ?? Login Flow

```
User visits /Login
    ?
Enters email & password
    ?
Submits form (with reCAPTCHA)
    ?
reCAPTCHA Validation
    ?? FAIL ? Show error
    ?? PASS ? Continue
        ?
    Find user by email
        ?? NOT FOUND ? "Invalid credentials"
        ?? FOUND ? Continue
            ?
        Check if account locked
            ?? LOCKED ? Show lockout message + remaining time
            ?           Log audit: "Login Failed - Account Locked"
            ?           Return
            ?? NOT LOCKED ? Continue
                ?
            Check if lockout expired
                ?? EXPIRED ? Reset lockout, continue
                ?? NOT EXPIRED ? Continue
                    ?
                Check for existing session
                    ?? EXISTS ? Show warning about multiple devices
                    ?? Continue
                        ?
                    Verify password
                        ?? INVALID ? Increment failed attempts
                        ?           ?? Attempts >= 3 ? Lock account for 5 min
                        ?           ?                   Log: "Account Locked"
                        ?           ?                   Show lockout message
                        ?           ?? Attempts < 3 ? Show remaining attempts
                        ?                             Log: "Login Failed"
                        ?                             Return
                        ?? VALID ? Reset failed attempts
                                   Generate session ID
                                   Store session in database
                                   Create secure session
                                   Log: "Login Successful"
                                   Redirect to /Home
```

---

## ?? Home Page Flow

```
User navigates to /Home
    ?
Check if authenticated
    ?? NO ? Redirect to /Login
    ?? YES ? Continue
        ?
    Validate session
        ?? INVALID/EXPIRED ? Clear session
        ?                    Redirect to /Login?timeout=true
        ?? VALID ? Continue
            ?
        Get user ID from session
            ?
        Load user from database
            ?
        Check session ID match
            ?? MISMATCH ? Multiple login detected
            ?            Log: "Session Terminated"
            ?            Logout user
            ?            Redirect to /Login
            ?? MATCH ? Continue
                ?
            Decrypt NRIC for display
                ?
            Decode "Who Am I" for display
                ?
            Load recent audit logs (last 10)
                ?
            Update session activity timestamp
                ?
            Display homepage with:
                - User information
                - Decrypted NRIC
                - Resume link
                - Who Am I text
                - Session info
                - Recent activities
                - Logout button
```

---

## ?? Change Password Flow

```
User clicks "Change Password"
    ?
Navigate to /ChangePassword (requires auth)
    ?
Enter current & new passwords
    ?
Submit form
    ?
Server-side validation
    ?? New password strength check
    ?   ?? WEAK ? Show error
    ?   ?? STRONG ? Continue
    ?? Check minimum password age
    ?   ?? Too soon (< 5 min) ? Show error with wait time
    ?   ?? OK ? Continue
    ?? Check password history (last 2)
        ?? REUSED ? Show error "Cannot reuse last 2 passwords"
        ?? NEW ? Continue
            ?
        Verify current password
            ?? INVALID ? Show error
            ?? VALID ? Continue
                ?
            Save current password to history
                ?
            Change password
                ?
            Update LastPasswordChangedDate
                ?
            Log: "Password Changed"
                ?
            Refresh sign-in
                ?
            SUCCESS ? Show success message
```

---

## ?? Logout Flow

```
User clicks Logout
    ?
Get user ID from session
    ?
Find user in database
    ?
Clear CurrentSessionId
    ?
Clear SessionCreatedAt
    ?
Update user in database
    ?
Log: "Logout - User logged out"
    ?
Sign out (Identity)
    ?
Clear all session data
    ?
Redirect to /Login
```

---

## ?? Session Validation (Every Request)

```
Request to protected page
    ?
Check session exists
    ?? NO ? Redirect to /Login
    ?? YES ? Continue
        ?
    Get session data:
        - UserId
        - SessionId
        - SessionCreatedAt
        ?
    Calculate time since creation
        ?? > 15 minutes ? EXPIRED
        ?                Clear session
        ?                Redirect to /Login?timeout=true
        ?? < 15 minutes ? VALID
            ?
        Load user from database
            ?
        Compare session IDs
            ?? MISMATCH ? Multiple login
            ?            Logout
            ?            Redirect to /Login
            ?? MATCH ? Allow access
                ?
            Update LastActivity timestamp
                ?
            Continue with request
```

---

## ?? Rate Limiting Flow

```
Login attempt
    ?
Get user account
    ?
Check FailedLoginAttempts counter
    ?? = 0 ? Clean record
    ?? = 1 ? First failed attempt
    ?? = 2 ? Second failed attempt
    ?? >= 3 ? Account locked
        ?
Password verification
    ?? FAIL ? FailedLoginAttempts++
    ?        ?? Now >= 3 ? Lock account
    ?        ?            Set AccountLockedUntil = Now + 5 min
    ?        ?            Log: "Account Locked"
    ?        ?            Show: "Account locked for 5 minutes"
    ?        ?? Now < 3 ? Show remaining attempts
    ?                     Log: "Login Failed"
    ?? SUCCESS ? Reset FailedLoginAttempts to 0
                Clear AccountLockedUntil
                Continue login
```

---

## ?? Auto Account Recovery Flow

```
Login attempt with locked account
    ?
Check AccountLockedUntil
    ?? NULL ? Not locked, continue
    ?? HAS VALUE ? Compare with current time
        ?? Now < LockedUntil ? Still locked
        ?                      Calculate remaining time
        ?                      Show: "Try again in X minutes"
        ?? Now >= LockedUntil ? Lockout expired
                                Reset FailedLoginAttempts to 0
                                Clear AccountLockedUntil
                                Continue login attempt
```

---

## ?? reCAPTCHA Flow

```
User submits form (Login or Register)
    ?
JavaScript intercepts submit
    ?
Call grecaptcha.execute()
    ?
Google reCAPTCHA v3 analyzes:
    - Mouse movements
    - Typing patterns
    - Browser data
    - Previous interactions
    ?
Generate token with score (0.0 - 1.0)
    ?
Add token to form as hidden field
    ?
Submit form to server
    ?
Server validates token with Google
    ?
Check score
    ?? < 0.5 ? Likely bot
    ?         Show error
    ?         Reject request
    ?? >= 0.5 ? Likely human
                Continue processing
```

---

## ?? Encryption Flow

### NRIC Encryption (During Registration)
```
User enters: S1234567A
    ?
On server:
    ?
EncryptionService.Encrypt(nric)
    ?
Create AES cipher
    - Key: 32-byte key from config
    - IV: 16-byte IV from config
    ?
Encrypt plaintext
    ?
Convert to Base64 string
    ?
Store in database: "xJ8kP2mN..."
```

### NRIC Decryption (On Home Page)
```
Load from database: "xJ8kP2mN..."
    ?
EncryptionService.Decrypt(encrypted)
    ?
Convert from Base64 to bytes
    ?
Create AES decipher
    - Same key and IV
    ?
Decrypt to plaintext
    ?
Display: S1234567A
```

---

## ?? Audit Logging Flow

```
Significant event occurs:
    - Login success
    - Login failure
    - Logout
    - Password change
    - Account locked
    - Session terminated
    ?
Call AuditService.LogAsync()
    ?
Create AuditLog record:
    - UserId
    - Action (e.g., "Login Successful")
    - Details (optional)
    - IP Address
    - Timestamp
    ?
Save to database
    ?
Display on Home page (last 10 logs)
```

---

## ??? Input Validation Flow

### Client-Side
```
User types in input field
    ?
JavaScript input event
    ?
Apply sanitization:
    - Remove < and > characters
    - (Except for "Who Am I" field)
    ?
Show validation errors if any
    ?
Enable/disable submit button
```

### Server-Side
```
Form submitted
    ?
Model binding
    ?
Data Annotations validation:
    - [Required]
    - [EmailAddress]
    - [StringLength]
    - [RegularExpression]
    ?
Custom validation:
    - Password strength
    - Age check
    - File type/size
    - Duplicate email
    ?
If valid ? Process
If invalid ? Return with errors
```

---

## ?? Error Handling Flow

```
Error occurs anywhere in app
    ?
Is Development environment?
    ?? YES ? Show detailed error page
    ?? NO ? Use error handler
        ?
    Redirect to /Error
        ?
    Get HTTP status code
        ?? 404 ? "Page Not Found"
        ?? 403 ? "Access Forbidden"
        ?? 401 ? "Unauthorized"
        ?? 500 ? "Internal Server Error"
        ?? Other ? Generic error message
            ?
        Display custom error page
            - Error code
            - User-friendly message
            - Navigation options
```

---

## ?? Complete User Journey

```
1. REGISTRATION
   User ? /Register ? Fill form ? Validate ? Encrypt NRIC ? Save ? Success

2. FIRST LOGIN
   User ? /Login ? reCAPTCHA ? Verify ? Create session ? /Home

3. VIEW PROFILE
   User ? /Home ? Validate session ? Decrypt data ? Display

4. CHANGE PASSWORD
   User ? /ChangePassword ? Validate ? Check history ? Update ? Log

5. LOGOUT
   User ? Click Logout ? Clear session ? Clear DB session ? /Login

6. SECOND LOGIN (SAME DEVICE)
   User ? /Login ? Verify ? Create new session ? /Home

7. SECOND LOGIN (DIFFERENT DEVICE)
   User ? /Login ? Detect multiple ? Terminate old session ? Create new ? /Home

8. FAILED LOGIN (3x)
   User ? /Login ? Wrong password (1) ? Wrong (2) ? Wrong (3) ? LOCKED

9. WAIT & RETRY
   Wait 5 min ? /Login ? Auto-unlock ? Verify ? Success

10. SESSION TIMEOUT
    User idle 15 min ? Next request ? Session invalid ? /Login?timeout=true
```

---

## ?? Data Flow Summary

```
USER INPUT ? CLIENT VALIDATION ? SERVER VALIDATION ? BUSINESS LOGIC ? DATABASE

Examples:

NRIC: S1234567A ? Format check ? Regex validation ? AES Encryption ? [Encrypted]

Password: Test@Pass123 ? Strength check ? Complexity check ? PBKDF2 Hash ? [Hashed]

Email: user@test.com ? Format check ? Unique check ? Store ? [Plaintext]

Resume: file.pdf ? Type check ? Size check ? Save file ? [Path stored]

Who Am I: <script>Hi ? Allow special ? HTML Encode ? Store ? [Encoded]
```

---

These flows represent the complete security architecture of the application!
