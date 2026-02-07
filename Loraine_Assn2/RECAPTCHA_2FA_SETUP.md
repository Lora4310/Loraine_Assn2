# reCAPTCHA & 2FA Setup Guide

## ?? Setting Up reCAPTCHA v3

### Step 1: Get reCAPTCHA Keys

1. **Visit Google reCAPTCHA Admin Console:**
   - Go to: https://www.google.com/recaptcha/admin/create

2. **Register Your Site:**
   - **Label:** Ace Job Agency (or any name you prefer)
   - **reCAPTCHA type:** Select **reCAPTCHA v3**
   - **Domains:** Add the following:
     - `localhost`
     - `127.0.0.1`
     - (Add your production domain if deploying)
   - Accept the Terms of Service
   - Click **Submit**

3. **Copy Your Keys:**
   You'll receive two keys:
   - **Site Key** (starts with 6L...)
   - **Secret Key** (starts with 6L...)

### Step 2: Update appsettings.json

Open `appsettings.json` and replace the placeholder values:

```json
"RecaptchaSettings": {
  "SiteKey": "PASTE_YOUR_SITE_KEY_HERE",
  "SecretKey": "PASTE_YOUR_SECRET_KEY_HERE"
}
```

**Example:**
```json
"RecaptchaSettings": {
  "SiteKey": "6LcXXXXXXXXXXXXXXXXXXXXXXXXXXXXXXXXXX",
  "SecretKey": "6LcYYYYYYYYYYYYYYYYYYYYYYYYYYYYYYYYYYY"
}
```

### Step 3: Test reCAPTCHA

1. **Stop and restart your application** (Hot reload may not apply configuration changes)
2. Navigate to the Register page: `https://localhost:5001/Register`
3. Fill in the form and click **Register**
4. You should see:
   - A small reCAPTCHA badge in the bottom-right corner
   - The form submits successfully (if all validations pass)

### Troubleshooting reCAPTCHA

#### ? "reCAPTCHA validation failed"
**Cause:** Invalid keys or wrong reCAPTCHA version
**Solution:** 
- Verify you're using reCAPTCHA v3 (not v2)
- Double-check your Site Key and Secret Key
- Make sure `localhost` is in allowed domains

#### ? Nothing happens when clicking Register
**Cause:** JavaScript error or missing keys
**Solution:**
- Open browser Developer Tools (F12) ? Console tab
- Check for JavaScript errors
- Verify reCAPTCHA script is loading
- If keys are not configured, the form will submit without reCAPTCHA (development mode)

#### ? "Invalid domain for site key"
**Cause:** Domain not registered
**Solution:**
- Go back to reCAPTCHA admin console
- Edit your site
- Add `localhost` and `127.0.0.1` to domains

---

## ?? Setting Up Two-Factor Authentication (2FA)

### Overview
2FA adds an extra layer of security by requiring users to enter a code from their authenticator app when logging in.

### For Users: Enabling 2FA During Registration

1. **Register a New Account:**
   - Go to `/Register`
   - Fill in all required fields
   - ? **Check the box:** "Enable Two-Factor Authentication (2FA)"
   - Click **Register**

2. **Setup Authenticator App:**
   - After successful registration, login with your credentials
   - You'll be redirected to the 2FA setup page
   - Follow the on-screen instructions

### For Users: Setting Up 2FA After Registration

1. **Login** to your account
2. You'll be automatically redirected to `/Setup2FA` if you enabled 2FA but haven't set it up yet

### 2FA Setup Process

#### Step 1: Install Authenticator App
Download one of these apps on your smartphone:
- **Google Authenticator** (iOS/Android) - Recommended
- **Microsoft Authenticator** (iOS/Android)
- **Authy** (iOS/Android)
- **1Password** (iOS/Android/Desktop)

#### Step 2: Scan QR Code
1. Open your authenticator app
2. Tap "Add Account" or "Scan QR Code"
3. Point your camera at the QR code on screen
4. The app will add "Ace Job Agency" with your email

**Alternative:** If you can't scan, enter the key manually:
- In your authenticator app, choose "Enter a setup key"
- Type or paste the displayed key
- Account name: Your email
- Key type: Time-based

#### Step 3: Enter Verification Code
1. Your authenticator app will show a 6-digit code
2. Enter this code in the verification field
3. Click "Verify and Enable 2FA"

#### Step 4: Save Recovery Codes
- You'll receive 10 recovery codes
- **IMPORTANT:** Save these codes securely!
- You can use them to login if you lose your phone
- Each code can only be used once

---

## ?? Using 2FA to Login

### Login Process with 2FA Enabled

1. **Enter Email and Password**
   - Go to `/Login`
   - Enter your email and password
   - Click **Login**

2. **Enter 2FA Code**
   - You'll be redirected to a 2FA verification page
   - Open your authenticator app
   - Find "Ace Job Agency" account
   - Enter the current 6-digit code
   - Click **Verify Code**

3. **Success!**
   - You'll be logged in and redirected to your dashboard

### Using Recovery Codes

If you lost your phone or can't access your authenticator app:

1. On the 2FA verification page, look for "Use recovery code" (if implemented)
2. Enter one of your saved recovery codes
3. You'll be logged in
4. **Important:** Set up 2FA again with your new device

---

## ?? Testing 2FA Flow

### Test Scenario 1: Register with 2FA

1. Navigate to `/Register`
2. Fill in all fields:
   ```
   First Name: Test
   Last Name: User
   Gender: Male
   NRIC: S1234567B
   Email: test2fa@example.com
   Date of Birth: 1990-01-01
   Password: Test@Password123
   ? Enable Two-Factor Authentication: CHECKED
   ```
3. Upload a resume file
4. Click **Register**
5. Login with email and password
6. You should be redirected to `/Setup2FA`

### Test Scenario 2: Login with 2FA

1. Complete 2FA setup (as above)
2. Logout
3. Login again with email: `test2fa@example.com` and password: `Test@Password123`
4. You should see the 2FA code entry page
5. Open Google Authenticator (or your app)
6. Enter the 6-digit code
7. Click **Verify Code**
8. You should be logged in to `/Home`

### Test Scenario 3: Invalid 2FA Code

1. During 2FA verification, enter: `123456` (wrong code)
2. You should see: "Invalid authentication code. Please try again."
3. Enter the correct code from your app
4. Login should succeed

---

## ??? Technical Implementation Details

### What's Implemented

#### Registration Page (Register.cshtml)
- ? reCAPTCHA v3 integration
- ? 2FA enable checkbox
- ? Loading spinner on submit
- ? Proper error handling
- ? Works even if reCAPTCHA is not configured (for development)

#### Login Page (Login.cshtml)
- ? reCAPTCHA v3 integration
- ? Two-factor code entry
- ? Conditional rendering (password login OR 2FA verification)
- ? Auto-format 6-digit code input

#### 2FA Setup Page (Setup2FA.cshtml)
- ? QR code generation
- ? Manual key display
- ? Code verification
- ? Recovery codes generation
- ? Audit logging

#### Security Features
- ? Authenticator key is unique per user
- ? Recovery codes are generated and can be used once
- ? 2FA is optional during registration
- ? All 2FA activities are logged in audit logs

---

## ?? Verification Checklist

### reCAPTCHA Verification
- [ ] reCAPTCHA v3 badge appears on Register and Login pages
- [ ] Forms submit successfully
- [ ] Console shows no JavaScript errors
- [ ] reCAPTCHA token is sent to server
- [ ] Server validates token successfully

### 2FA Verification
- [ ] 2FA checkbox appears on registration form
- [ ] User can register with 2FA enabled
- [ ] User is redirected to Setup2FA on first login
- [ ] QR code displays correctly
- [ ] Authenticator app can scan QR code
- [ ] Manual key entry works
- [ ] 6-digit code verification works
- [ ] Recovery codes are displayed
- [ ] User can login with 2FA code
- [ ] Invalid codes are rejected
- [ ] Audit logs show 2FA activities

---

## ?? Important Notes

### reCAPTCHA
1. **Never commit your Secret Key to source control** - use environment variables or Azure Key Vault in production
2. **Score threshold is 0.5** - adjust if needed in code
3. **Test thoroughly** - reCAPTCHA may score real users differently than development

### 2FA
1. **Recovery codes are critical** - users must save them securely
2. **Lost phone = locked out** - ensure recovery process is clear
3. **2FA is optional** - users can choose not to enable it
4. **QR code library** - Uses qrcodejs (CDN), ensure it's accessible

### Development
- Application works WITHOUT reCAPTCHA keys configured (for testing)
- You'll see a warning in console if keys are not set
- Forms will submit normally without reCAPTCHA in development mode

---

## ?? Quick Reference

### reCAPTCHA Admin
- URL: https://www.google.com/recaptcha/admin

### Authenticator Apps
- Google Authenticator: https://play.google.com/store/apps/details?id=com.google.android.apps.authenticator2
- Microsoft Authenticator: https://www.microsoft.com/en-us/account/authenticator
- Authy: https://authy.com/download/

### Key Files
- `Pages/Register.cshtml` - Registration with reCAPTCHA & 2FA option
- `Pages/Login.cshtml` - Login with reCAPTCHA & 2FA verification
- `Pages/Setup2FA.cshtml` - 2FA setup page
- `appsettings.json` - reCAPTCHA configuration

---

## ?? Next Steps

1. ? Get reCAPTCHA keys from Google
2. ? Update appsettings.json
3. ? Restart your application
4. ? Test registration with reCAPTCHA
5. ? Test registration with 2FA enabled
6. ? Test login with 2FA
7. ? Save this guide for reference!

---

**You're all set! Both reCAPTCHA and 2FA are now fully implemented and ready to use.** ??
