$urlOnnx = "https://huggingface.co/friyin/vits-piper-es_ES-carlfm-high/resolve/main/es_ES-carlfm-high.onnx"
$urlJson = "https://huggingface.co/friyin/vits-piper-es_ES-carlfm-high/resolve/main/es_ES-carlfm-high.onnx.json"

$destDir = "c:\Users\redro\Desktop\Proyectos\Habilidades antigravity\apps\AEVC\piper\voices"
if (!(Test-Path $destDir)) { New-Item -ItemType Directory -Path $destDir -Force }

$onnxFile = Join-Path $destDir "es_ES-carlfm-high.onnx"
$jsonFile = Join-Path $destDir "es_ES-carlfm-high.onnx.json"

Write-Host "Downloading CarlFM High Quality Voice..."
Invoke-WebRequest -Uri $urlOnnx -OutFile $onnxFile
Invoke-WebRequest -Uri $urlJson -OutFile $jsonFile
Write-Host "Done! CarlFM Installed."
