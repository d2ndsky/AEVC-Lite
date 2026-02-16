$urlOnnx = "https://huggingface.co/rhasspy/piper-voices/resolve/main/es/es_ES/mls_10246/low/es_ES-mls_10246-low.onnx"
$urlJson = "https://huggingface.co/rhasspy/piper-voices/resolve/main/es/es_ES/mls_10246/low/es_ES-mls_10246-low.onnx.json"

$destDir = "c:\Users\redro\Desktop\Proyectos\Habilidades antigravity\apps\AEVC\piper\voices"
if (!(Test-Path $destDir)) { New-Item -ItemType Directory -Path $destDir -Force }

$onnxFile = Join-Path $destDir "es_ES-mls_10246-low.onnx"
$jsonFile = Join-Path $destDir "es_ES-mls_10246-low.onnx.json"

Write-Host "Downloading Aldona Voice..."
Invoke-WebRequest -Uri $urlOnnx -OutFile $onnxFile
Invoke-WebRequest -Uri $urlJson -OutFile $jsonFile

Write-Host "Done! Aldona Installed."
