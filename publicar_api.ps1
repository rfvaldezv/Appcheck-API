# =========================================================
# SCRIPT DE PUBLICACIÓN APICHECK API
# =========================================================
# Ejecutar desde: C:\Aplica\Appcheck_API
# Uso: .\publicar_api.ps1
# =========================================================

$ErrorActionPreference = "Stop"

Write-Host "`n=========================================" -ForegroundColor Cyan
Write-Host "  PUBLICANDO APICHECK API (.NET 10)" -ForegroundColor Cyan
Write-Host "=========================================" -ForegroundColor Cyan

cd C:\Aplica\Appcheck_API

# 1. Limpiar carpeta anterior
Write-Host "`n[1/5] Limpiando carpeta de publicacion..." -ForegroundColor Yellow
Remove-Item -Path ".\publish_scd" -Recurse -Force -ErrorAction SilentlyContinue

# 2. Publicar
Write-Host "`n[2/5] Compilando en modo Release..." -ForegroundColor Yellow
dotnet publish -c Release -r win-x64 --self-contained true -o ./publish_scd

if ($LASTEXITCODE -ne 0) {
    Write-Host "`nERROR en la publicacion. Abortando." -ForegroundColor Red
    exit 1
}

# 3. Asegurar carpeta Models
Write-Host "`n[3/5] Asegurando carpeta de modelos..." -ForegroundColor Yellow
New-Item -ItemType Directory -Path ".\publish_scd\Models" -Force | Out-Null

# 4. Copiar TODOS los modelos ONNX desde bin/Debug
Write-Host "`n[4/5] Copiando modelos ONNX..." -ForegroundColor Yellow
Copy-Item "C:\Aplica\Appcheck_API\AppCheck.API\bin\Debug\net10.0\Models\*.onnx" -Destination ".\publish_scd\Models\" -Force

# 5. Verificar modelos
Write-Host "`nModelos en el publish:" -ForegroundColor Green
Get-ChildItem ".\publish_scd\Models\*.onnx" | Select-Object Name, @{N='MB';E={[math]::Round($_.Length/1MB,2)}} | Format-Table -AutoSize

# 6. Verificar web.config (necesario para IIS)
if (Test-Path ".\publish_scd\web.config") {
    Write-Host "OK: web.config presente (listo para IIS)" -ForegroundColor Green
} else {
    Write-Host "AVISO: web.config NO encontrado. Revisa la configuracion." -ForegroundColor Yellow
}

# 7. Comprimir
Write-Host "`n[5/5] Comprimiendo..." -ForegroundColor Yellow
$fecha = Get-Date -Format 'yyyyMMdd_HHmmss'
$zip = ".\publish_scd_$fecha.zip"
Compress-Archive -Path ".\publish_scd\*" -DestinationPath $zip -Force

# 8. Resultado final
Write-Host "`n=========================================" -ForegroundColor Green
Write-Host "  PUBLICACION COMPLETA" -ForegroundColor Green
Write-Host "=========================================" -ForegroundColor Green
Get-Item $zip | Select-Object Name, @{N='MB';E={[math]::Round($_.Length/1MB,2)}}, LastWriteTime | Format-Table -AutoSize

Write-Host "`nRecuerda: NO sobreescribir los .json en el VPS (appsettings.json, etc.)" -ForegroundColor Cyan
Write-Host "Solo copia los .dll, .exe, Models/ y web.config" -ForegroundColor Cyan
