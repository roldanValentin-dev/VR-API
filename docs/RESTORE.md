# Restore de VR-API

Procedimiento verificado el 2026-12-30 contra el backup del 2026-12-22.

## Cuándo usar este documento

- La netbook se rompió → recuperar en otra máquina.
- La DB se corrompió → volver al último backup.
- Borraste algo por error → volver a un backup anterior.

## Prerrequisitos

- Docker Desktop instalado y corriendo.
- Repo clonado (`git clone`).
- `.env` con secretos (password manager).
- Acceso a `C:\Backups\VR-API\` o a Google Drive.

## Restore completo (netbook nueva)

### 1) Preparar el entorno

```powershell
git clone https://github.com/roldanValentin-dev/VR-API.git
cd VR-API
# Copiar .env desde password manager a la raíz del repo
docker-compose up -d