# Configura los secretos de desarrollo usando dotnet user-secrets.
# Ejecutar UNA SOLA VEZ desde la carpeta raíz del proyecto.
# Los valores se guardan fuera del repositorio (~\AppData\Roaming\Microsoft\UserSecrets\).

$projectPath = $PSScriptRoot

Write-Host "Configurando User Secrets para MediCare.API..." -ForegroundColor Cyan

dotnet user-secrets --project $projectPath set "Jwt:Key" "REEMPLAZAR_CON_CLAVE_ALEATORIA_MIN_32_CHARS"
dotnet user-secrets --project $projectPath set "Seed:AdminEmail" "admin@mdental.mx"
dotnet user-secrets --project $projectPath set "Seed:AdminPassword" "REEMPLAZAR_CON_LA_CONTRASEÑA_REAL"
dotnet user-secrets --project $projectPath set "Seed:AdminNombre" "Admin"
dotnet user-secrets --project $projectPath set "Seed:AdminApellidos" "Mdental"

Write-Host ""
Write-Host "Secretos configurados. Edita los valores REEMPLAZAR_* antes de iniciar la app." -ForegroundColor Yellow
Write-Host "Para ver los secretos: dotnet user-secrets list --project ." -ForegroundColor Gray
