$ErrorActionPreference = "Stop"

$piperUrl = "https://github.com/rhasspy/piper/releases/download/2023.11.14-2/piper_windows_amd64.zip"
$voiceModelUrl = "https://huggingface.co/rhasspy/piper-voices/resolve/v1.0.0/es/es_ES/sharvard/medium/es_ES-sharvard-medium.onnx?download=true"
$voiceJsonUrl = "https://huggingface.co/rhasspy/piper-voices/resolve/v1.0.0/es/es_ES/sharvard/medium/es_ES-sharvard-medium.onnx.json?download=true"

$installDir = Join-Path $PSScriptRoot "piper"
$voiceDir = Join-Path $installDir "voices"

Write-Host "Creating installation directories..."
if (!(Test-Path $installDir)) { New-Item -ItemType Directory -Path $installDir | Out-Null }
if (!(Test-Path $voiceDir)) { New-Item -ItemType Directory -Path $voiceDir | Out-Null }

$zipPath = Join-Path $installDir "piper.zip"

if (!(Test-Path (Join-Path $installDir "piper.exe"))) {
    Write-Host "Downloading Piper TTS from $piperUrl..."
    Invoke-WebRequest -Uri $piperUrl -OutFile $zipPath
    
    Write-Host "Extracting Piper..."
    Expand-Archive -Path $zipPath -DestinationPath $installDir -Force
    
    # Move files from subfolder if needed (piper_windows_amd64/piper.exe -> piper/piper.exe)
    $subFolder = Join-Path $installDir "piper"
    if (Test-Path $subFolder) {
        Get-ChildItem $subFolder | Move-Item -Destination $installDir -Force
        Remove-Item $subFolder -Recurse -Force
    }
    
    Remove-Item $zipPath -Force
}
else {
    Write-Host "Piper already installed."
}

$voiceModelPath = Join-Path $voiceDir "es_ES-sharvard-medium.onnx"
$voiceJsonPath = Join-Path $voiceDir "es_ES-sharvard-medium.onnx.json"

if (!(Test-Path $voiceModelPath)) {
    Write-Host "Downloading Voice Model..."
    Invoke-WebRequest -Uri $voiceModelUrl -OutFile $voiceModelPath
}

if (!(Test-Path $voiceJsonPath)) {
    Write-Host "Downloading Voice Config..."
    Invoke-WebRequest -Uri $voiceJsonUrl -OutFile $voiceJsonPath
}

Write-Host "Piper and Voice Model installed successfully!"
Write-Host "Path: $installDir"
