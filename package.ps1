$ErrorActionPreference = "Stop"

$iscc = "C:\Users\redro\AppData\Local\Programs\Inno Setup 6\ISCC.exe"
if (!(Test-Path $iscc)) {
    throw "Inno Setup compiler (ISCC.exe) not found at $iscc. Please check installation."
}

Write-Host "--- 🔨 Building and Publishing AEVC ---" -ForegroundColor Cyan
dotnet publish -c Release --os win --arch x64 --self-contained true

Write-Host "--- 📦 Compiling Installer with Inno Setup ---" -ForegroundColor Cyan
& $iscc aevc_installer.iss

Write-Host "--- ✅ Done! Installer created in InstallerOutput folder. ---" -ForegroundColor Green
