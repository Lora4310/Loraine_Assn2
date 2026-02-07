# ?? IMMEDIATE ACTION REQUIRED

## ?? Your forms (Register/Login) won't work until you do this:

---

## Step 1: Get FREE reCAPTCHA Keys (2 minutes)

### Click this link: 
# https://www.google.com/recaptcha/admin/create

### Fill in:
```
Label:          Ace Job Agency
reCAPTCHA type: ? reCAPTCHA v3  ?? IMPORTANT: Choose v3, NOT v2!
Domains:        localhost
                127.0.0.1
```

### Click: Submit

### You'll see two keys:
```
Site Key:    6LcXXXXXXXXXXXXXXX...  ?? Copy this
Secret Key:  6LcYYYYYYYYYYYYYYY...  ?? Copy this
```

---

## Step 2: Update Your appsettings.json

### Open: `Loraine_Assn2/appsettings.json`

### Find this section (around line 14):
```json
"RecaptchaSettings": {
  "SiteKey": "your-recaptcha-site-key",      ?? Replace this
  "SecretKey": "your-recaptcha-secret-key"   ?? Replace this
}
```

### Paste your REAL keys:
```json
"RecaptchaSettings": {
  "SiteKey": "6LcXXXXXXXXXXXXXXX...",     ?? Your Site Key
  "SecretKey": "6LcYYYYYYYYYYYYYYY..."    ?? Your Secret Key
}
```

### SAVE the file (Ctrl+S)

---

## Step 3: RESTART Your App

### ?? CRITICAL - Hot reload doesn't work for config changes!

### If running in Visual Studio:
1. Click ?? **Stop Debugging** button (or Shift+F5)
2. Click ?? **Start Debugging** button (or F5)

### If running in terminal:
```bash
# Press Ctrl+C to stop
# Then run again:
dotnet run
```

---

## Step 4: Test It Works

### Open your browser:
```
https://localhost:5001/Register
```

### You should see:
- ? Small reCAPTCHA badge in bottom-right corner
- ? When you click "Register", button shows "Processing..."
- ? Form submits successfully

### If nothing happens:
- ? Check browser console (F12) for errors
- ? Verify you updated appsettings.json correctly
- ? Make sure you RESTARTED the app

---

## ?? That's It!

### Now test these features:

1. **Register a new user**
   - Go to `/Register`
   - Fill in all fields
   - Upload a resume file
   - Choose strong password (12+ chars)
   - ? Optional: Check "Enable 2FA"
   - Click Register

2. **Login**
   - Go to `/Login`
   - Enter your email and password
   - If 2FA enabled: Enter 6-digit code from app
   - Click Login

3. **View Dashboard**
   - See your profile info
   - NRIC is decrypted and displayed
   - View your activity logs
   - Test logout

---

## ?? Bonus: Setup 2FA (Optional)

### If you enabled 2FA during registration:

1. **Download Google Authenticator** on your phone
   - iOS: App Store ? Search "Google Authenticator"
   - Android: Play Store ? Search "Google Authenticator"

2. **After first login, you'll see:**
   - QR code
   - Manual entry key

3. **In Google Authenticator app:**
   - Tap "+"
   - Tap "Scan QR code"
   - Point camera at screen
   - Done! You'll see "Ace Job Agency" with 6-digit code

4. **Enter the code to verify**

5. **SAVE YOUR RECOVERY CODES!**
   - Write them down
   - Store somewhere safe
   - You'll need them if you lose your phone

---

## ? Still Not Working?

### Open `FIXES_SUMMARY.md` for detailed troubleshooting

### Or check console:
```bash
# Press F12 in browser
# Go to Console tab
# Look for red errors
# Copy error message and search in documentation
```

---

## ?? Quick Reference

| What | Where |
|------|-------|
| Get reCAPTCHA Keys | https://www.google.com/recaptcha/admin/create |
| Update Config | `appsettings.json` ? RecaptchaSettings |
| Restart App | Stop (Shift+F5) ? Start (F5) |
| Test Registration | https://localhost:5001/Register |
| Test Login | https://localhost:5001/Login |
| Detailed Guide | `RECAPTCHA_2FA_SETUP.md` |
| Troubleshooting | `FIXES_SUMMARY.md` |

---

**YOU MUST DO STEPS 1-3 BEFORE TESTING!**

Without reCAPTCHA keys, the Register and Login buttons won't submit the forms.

---

? Takes 5 minutes total
? Free (Google reCAPTCHA is free)
? Required for the application to work properly
? Part of the assignment requirements (5%)

**DO IT NOW! ??**
