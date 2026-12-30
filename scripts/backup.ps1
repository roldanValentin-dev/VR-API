#Requires -Version 5.1
<#
.SYNOPSIS
    Backup diario de VR-API: SQL dump completo + CSV en subcarpeta + copia a Google Drive.
.DESCRIPTION
    - pg_dump completo con --clean --if-exists (restaura sobre DB existente)
    - CSV en subcarpeta csv/ (solo tablas relevantes)
    - Copia a Google Drive (G:\Mi unidad\VR-API-Backups)
    - Retención: 30 días local, 90 días en Google Drive
    - Log en C:\Backups\VR-API\logs\
#>

# ═══════════════════════════════════════════════════════════════════════
# CONFIGURACIÓN
# ═══════════════════════════════════════════════════════════════════════
$container      = "softpan-postgres"
$dbName         = "SoftpanDB"
$dbUser         = "softpan"
$localBackupDir = "C:\Backups\VR-API"
$driveBackupDir = "G:\Mi unidad\VR-API-Backups"
$logDir         = "$localBackupDir\logs"
$retentionLocal = 30
$retentionDrive = 90

$date        = Get-Date -Format "yyyy-MM-dd"
$dateCompact = Get-Date -Format "yyyyMMdd"
$backupDir   = Join-Path $localBackupDir $date
$csvDir      = Join-Path $backupDir "csv"
$logFile     = Join-Path $logDir "backup_$dateCompact.log"

$tables = @(
    "ClientesOnline",
    "Pedidos",
    "PedidoDetalles",
    "Productos",
    "ConfiguracionesPago",
    "DatosBancarios",
    "DireccionesRetiro"
)

# ═══════════════════════════════════════════════════════════════════════
# SETUP
# ═══════════════════════════════════════════════════════════════════════
New-Item -ItemType Directory -Force -Path $localBackupDir | Out-Null
New-Item -ItemType Directory -Force -Path $logDir         | Out-Null
New-Item -ItemType Directory -Force -Path $backupDir      | Out-Null
New-Item -ItemType Directory -Force -Path $csvDir         | Out-Null

function Log {
    param([string]$msg, [string]$level = "INFO")
    $ts = Get-Date -Format "yyyy-MM-dd HH:mm:ss"
    $line = "[$ts] [$level] $msg"
    Write-Host $line
    try {
        $fs = [System.IO.File]::Open(
            $logFile,
            [System.IO.FileMode]::Append,
            [System.IO.FileAccess]::Write,
            [System.IO.FileShare]::ReadWrite)
        $sw = New-Object System.IO.StreamWriter($fs, [System.Text.Encoding]::UTF8)
        $sw.WriteLine($line)
        $sw.Flush()
        $sw.Close()
        $fs.Close()
    } catch {
        Write-Host "[WARN] No se pudo escribir al log: $_" -ForegroundColor Yellow
    }
}

function Write-Utf8NoBom {
    param([string]$Path, [string[]]$Lines)
    $enc = New-Object System.Text.UTF8Encoding $false
    [System.IO.File]::WriteAllLines($Path, $Lines, $enc)
}

# ═══════════════════════════════════════════════════════════════════════
# VALIDACIONES
# ═══════════════════════════════════════════════════════════════════════
Log "Iniciando backup VR-API — $date"

try {
    docker ps --format "{{.Names}}" | Out-Null
} catch {
    Log "ERROR: Docker no está corriendo o no responde" "ERROR"
    exit 1
}

$running = docker ps --filter "name=$container" --filter "status=running" --format "{{.Names}}"
if (-not $running) {
    Log "ERROR: contenedor '$container' no está running" "ERROR"
    exit 1
}
Log "Contenedor '$container' OK"

# ═══════════════════════════════════════════════════════════════════════
# 1) SQL DUMP — COMPLETO (en raíz del día)
# ═══════════════════════════════════════════════════════════════════════
$sqlFile = Join-Path $backupDir "softpan_$dateCompact.sql"
try {
    $dumpLines = docker exec $container pg_dump -U $dbUser -d $dbName --clean --if-exists
    if ($LASTEXITCODE -ne 0) { throw "pg_dump exit code $LASTEXITCODE" }
    Write-Utf8NoBom -Path $sqlFile -Lines $dumpLines
    $size = [math]::Round((Get-Item $sqlFile).Length / 1KB, 1)
    Log "SQL dump completo OK: $sqlFile ($size KB)"
} catch {
    Log "ERROR en pg_dump: $_" "ERROR"
    exit 1
}

# ═══════════════════════════════════════════════════════════════════════
# 2) CSV POR TABLA — en subcarpeta csv/
# ═══════════════════════════════════════════════════════════════════════
foreach ($table in $tables) {
    try {
        $csvFile = Join-Path $csvDir "${table}_$dateCompact.csv"
        $copySql = 'COPY (SELECT * FROM "' + $table + '") TO STDOUT WITH CSV HEADER'

        $csvLines = $copySql | docker exec -i $container psql -U $dbUser -d $dbName 2>&1

        if ($LASTEXITCODE -ne 0) {
            Log "CSV de $table falló: $($csvLines -join ' ')" "WARN"
            continue
        }
        Write-Utf8NoBom -Path $csvFile -Lines $csvLines
        Log "CSV OK: $table"
    } catch {
        Log "CSV de $table falló: $_" "WARN"
    }
}

# ═══════════════════════════════════════════════════════════════════════
# 3) COPIA A GOOGLE DRIVE (recursiva — preserva csv/ subfolder)
# ═══════════════════════════════════════════════════════════════════════
if (Test-Path $driveBackupDir) {
    try {
        $driveDirForToday = Join-Path $driveBackupDir $date
        New-Item -ItemType Directory -Force -Path $driveDirForToday | Out-Null
        Copy-Item -Path "$backupDir\*" -Destination $driveDirForToday -Recurse -Force
        Log "Copia a Google Drive OK: $driveDirForToday"
    } catch {
        Log "ERROR copiando a Google Drive: $_" "ERROR"
    }
} else {
    Log "WARN: carpeta de Google Drive no existe: $driveBackupDir" "WARN"
}

# ═══════════════════════════════════════════════════════════════════════
# 4) RETENCIÓN
# ═══════════════════════════════════════════════════════════════════════
$localCutoff = (Get-Date).AddDays(-$retentionLocal)
Get-ChildItem $localBackupDir -Directory -ErrorAction SilentlyContinue |
    Where-Object { $_.Name -match '^\d{4}-\d{2}-\d{2}$' -and $_.CreationTime -lt $localCutoff } |
    ForEach-Object {
        Log "Eliminando backup local: $($_.Name)"
        Remove-Item $_.FullName -Recurse -Force -ErrorAction SilentlyContinue
    }

if (Test-Path $driveBackupDir) {
    $driveCutoff = (Get-Date).AddDays(-$retentionDrive)
    Get-ChildItem $driveBackupDir -Directory -ErrorAction SilentlyContinue |
        Where-Object { $_.Name -match '^\d{4}-\d{2}-\d{2}$' -and $_.CreationTime -lt $driveCutoff } |
        ForEach-Object {
            Log "Eliminando backup Google Drive: $($_.Name)"
            Remove-Item $_.FullName -Recurse -Force -ErrorAction SilentlyContinue
        }
}

$logCutoff = (Get-Date).AddDays(-$retentionDrive)
Get-ChildItem $logDir -File -ErrorAction SilentlyContinue |
    Where-Object { $_.CreationTime -lt $logCutoff } |
    Remove-Item -Force -ErrorAction SilentlyContinue

Log "Backup completado OK"