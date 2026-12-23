param([Parameter(Mandatory=$true)][string]$CartellaBuild)
$ErrorActionPreference = 'Stop'
$build = (Resolve-Path -LiteralPath $CartellaBuild).Path
$python = Join-Path $PSScriptRoot '.venv/Scripts/python.exe'
if (!(Test-Path -LiteralPath $python)) { throw 'Creare prima .venv e installare requirements.txt' }
$dest = Join-Path $build 'ai'
if (Test-Path (Join-Path $dest 'ToBeChillAI.exe')) { throw 'Spostare la precedente build AI prima di creare la nuova.' }
$tmp = New-Item -ItemType Directory -Path (Join-Path ([IO.Path]::GetTempPath()) ([guid]::NewGuid().ToString()))
Push-Location $PSScriptRoot
try {
    & $python scarica_modello_ai.py
    if ($LASTEXITCODE -ne 0) { throw 'Verifica pesi fallita' }
    & $python -m pip install 'pyinstaller>=6.10,<7'
    if ($LASTEXITCODE -ne 0) { throw 'Installazione PyInstaller fallita' }
    & $python -m PyInstaller --console --onefile --name ToBeChillAI --distpath $dest --workpath $tmp.FullName --specpath $tmp.FullName --collect-all onnxruntime --add-data "$PSScriptRoot/models/face_detection_yunet_2023mar.onnx;models" --add-data "$PSScriptRoot/models/enet_b0_8_va_mtl.onnx;models" test_efficientnet.py
    if ($LASTEXITCODE -ne 0) { throw 'Build AI fallita' }
} finally {
    Pop-Location
    Remove-Item -LiteralPath $tmp.FullName -Recurse -Force
}
