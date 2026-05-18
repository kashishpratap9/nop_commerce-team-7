# Google Authentication Azure Configuration Fix

## Problem
After configuring Google Authentication plugin in nopCommerce admin panel with Client ID, Client Secret, and other settings, the Google sign-in button doesn't work on Azure deployment.

## Root Causes

### 1. **Incorrect Redirect URI in Google Cloud Console**
The most common issue is that the redirect URI configured in Google Cloud Console doesn't match your Azure application URL.

### 2. **Settings Not Persisting**
The localization keys you're seeing (`plugins.externalauth.google.clientid`, etc.) suggest the settings might not be properly saved to the database.

### 3. **Missing HTTPS Configuration**
Google OAuth requires HTTPS, and Azure deployments need proper SSL/TLS configuration.

## Solution Steps

### Step 1: Verify Database Settings
1. Connect to your Azure SQL Database
2. Run this query to check if settings are saved:
```sql
SELECT * FROM Setting 
WHERE Name LIKE '%Google%'
ORDER BY Name;
```

3. You should see entries like:
   - `GoogleExternalAuthSettings.ClientId`
   - `GoogleExternalAuthSettings.ClientSecret`
   - `GoogleExternalAuthSettings.LoginButtonText`
   - etc.

If these are missing, the settings weren't saved properly.

### Step 2: Configure Google Cloud Console Properly

1. Go to [Google Cloud Console](https://console.cloud.google.com/)
2. Select your project
3. Navigate to **APIs & Services** → **Credentials**
4. Find your OAuth 2.0 Client ID
5. Under **Authorized redirect URIs**, add **BOTH** of these:

   ```
   https://your-azure-app.azurewebsites.net/signin-google
   https://your-azure-app-name.azurewebsites.net/signin-google
   ```

   **IMPORTANT**: 
   - Use `https://` (not `http://`)
   - Use your actual Azure domain
   - The path must be `/signin-google` (this is ASP.NET Core's default)
   - Add both with and without custom domain if you have one

6. **Also add** (if testing locally):
   ```
   https://localhost:44350/signin-google
   ```

### Step 3: Re-configure Plugin in Admin Panel

1. Log into your nopCommerce admin on Azure
2. Go to **Configuration** → **External authentication methods**
3. Click **Configure** next to Google authentication
4. Re-enter all settings:
   - **Client ID**: From Google Cloud Console
   - **Client Secret**: From Google Cloud Console
   - **Login Button Text**: "Sign in with Google"
   - **Register Button Text**: "Register with Google"
   - **Display Order**: 0

5. Click **Save**
6. Verify success notification appears

### Step 4: Clear Application Cache

Since settings are cached, you need to force a reload:

**Option A: Restart Azure App Service**
1. Go to Azure Portal
2. Find your App Service
3. Click **Restart**

**Option B: Clear Cache via Admin**
1. In nopCommerce admin, go to **System** → **Maintenance**
2. Click **Clear cache**

### Step 5: Verify Plugin Installation

Run this SQL query to ensure the plugin is properly installed:

```sql
-- Check if plugin is installed and active
SELECT * FROM PluginDescriptor 
WHERE SystemName = 'ExternalAuth.Google';

-- Check localization resources
SELECT * FROM LocaleStringResource 
WHERE ResourceName LIKE '%ExternalAuth.Google%'
ORDER BY ResourceName;
```

If the plugin isn't listed, you may need to:
1. Go to **Configuration** → **Local plugins**
2. Find Google Authentication
3. Click **Install**
4. Restart the application

### Step 6: Check Azure Application Settings

In Azure Portal, verify these settings:

1. **App Service** → **Configuration** → **Application settings**
2. Ensure `ASPNETCORE_ENVIRONMENT` is set to `Production`
3. Check if there are any overrides for Google settings (environment variables take precedence)

### Step 7: Enable HTTPS Redirection

Ensure your Azure app forces HTTPS:

**In Azure Portal:**
1. Go to your App Service
2. **Settings** → **TLS/SSL settings**
3. Enable **HTTPS Only**

### Step 8: Test the Configuration

1. Clear browser cache and cookies
2. Go to your Azure site login page
3. You should see "Sign in with Google" button
4. Click it - it should redirect to Google
5. Sign in with Google account
6. Should redirect back to your site and log you in

## Troubleshooting

### Error: "redirect_uri_mismatch"
- The redirect URI in Google Console doesn't match
- Double-check: `https://your-domain.azurewebsites.net/signin-google`
- Must use HTTPS, not HTTP

### Error: "Google authentication module is not configured"
- Settings aren't in database or weren't saved
- Re-save the configuration in admin panel
- Restart the application

### Button Doesn't Appear
- Plugin might not be installed/enabled
- Check **Configuration** → **External authentication methods**
- Ensure "Is active" is checked

### Settings Show as Keys (plugins.externalauth.google.clientid)
This happens when:
1. **Localization resources aren't installed**
   - Uninstall and reinstall the plugin
   - Check the database for `LocaleStringResource` entries

2. **Wrong language is selected**
   - Check current language setting
   - Verify resources exist for that language

### Database Fix for Missing Resources

If localization resources are missing, run this SQL:

```sql
-- Check current resources
SELECT COUNT(*) FROM LocaleStringResource 
WHERE ResourceName LIKE 'Plugins.ExternalAuth.Google%';

-- If count is 0, the plugin wasn't properly installed
-- Solution: Uninstall and reinstall the plugin from admin panel
```

## Common Azure-Specific Issues

### 1. Connection String Issues
Ensure your connection string in Azure uses:
```
Server=tcp:your-server.database.windows.net,1433;Database=your-db;User ID=your-user;Password=your-password;Encrypt=True;TrustServerCertificate=False;Connection Timeout=30;
```

### 2. Application Insights Interfering
If you have App Insights enabled, check logs:
- Azure Portal → App Service → Monitoring → App Service logs
- Look for authentication errors

### 3. Firewall Rules
Ensure Azure SQL firewall allows your App Service:
- Azure Portal → SQL Database → Firewalls and virtual networks
- Add your App Service outbound IPs

## Verification Checklist

- [ ] Google Cloud Console has correct redirect URI
- [ ] Settings saved in database (check `Setting` table)
- [ ] Plugin is installed and active
- [ ] Localization resources exist in database
- [ ] HTTPS is enforced on Azure App Service
- [ ] Application restarted after configuration
- [ ] Browser cache cleared
- [ ] No environment variable overrides in Azure

## Additional Resources

**Important Redirect URI Pattern:**
```
https://{your-azure-domain}/signin-google
```

**NOT** these:
- ❌ `http://` (must be HTTPS)
- ❌ `/google/login-callback` (this is nopCommerce's internal route)
- ❌ `/GoogleAuthentication/LoginCallback` (this is also internal)

The ASP.NET Core Google middleware handles `/signin-google` automatically.

## Contact Support

If issue persists after following all steps:
1. Check Azure App Service logs
2. Enable detailed errors in web.config
3. Check browser console for JavaScript errors
4. Verify network tab shows correct redirect URL
