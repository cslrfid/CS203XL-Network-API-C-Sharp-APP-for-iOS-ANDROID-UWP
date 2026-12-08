# CS203XL RFID Reader App (UWP)

## Installation Procedure for Windows 10 / 11 (x64)

An internet connection is required during installation for automatic dependency downloads.

### 1. Prepare Windows

- On Windows 10 version 2004 or later and Windows 11, installation of trusted app packages is normally enabled by default.
- On earlier Windows 10 versions, enable installation of trusted apps from outside the Microsoft Store if required. If your computer is managed by an organization, consult your IT administrator.

### 2. Install the CS203XL certificate

1. Extract `CS203XLRFIDReaderApp.UWP_2.0.x_x64.zip`.
2. Double-click `CS203XLRFIDReaderApp.UWP_2.0.x_x64.cer`.
3. Verify that the certificate is the authorized CSL app-signing certificate before trusting it.
4. Click **Install Certificate**.
5. Select **Local Machine** and click **Next**. Administrator privileges may be required.
6. Select **Place all certificates in the following store** and click **Browse**.
7. For a verified self-signed app-signing certificate, select **Trusted People** and click **OK**. If CSL supplies a different certificate type, follow the confirmed CSL certificate deployment instructions instead.
8. Click **Next**, then **Finish**.

### 3. Install the CS203XL RFID Reader App

1. Double-click `CS203XLRFIDReaderApp.UWP_2.0.x.0_x64.appxbundle` in the extracted folder.
2. Click **Install** and allow the installation to complete.
3. Open the Windows Start menu and launch **CS203XL RFID Reader App**.

**Note:** `2.0.x` represents the actual software version in the downloaded package.
