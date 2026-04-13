# MediCare.API

Backend completo en ASP.NET Core 8 Web API para el sistema **MediCare**, orientado a clínicas y consultorios privados en México, con JWT, Entity Framework Core 8, SQL Server e integración para Angular 17.

## Qué incluye

- ASP.NET Core 8 Web API
- EF Core 8 con SQL Server
- JWT Bearer con claims requeridos
- CORS configurable
- Swagger con soporte para JWT
- Middleware global de excepciones
- Seed inicial de usuarios
- Endpoints REST para auth, médicos, pacientes, citas, expediente, recetas y dashboard
- `web.config` listo para IIS

## Punto importante que corregí del prompt

Tu especificación pide **soft delete** de pacientes usando `Activo = false`, pero la tabla `Pacientes` no traía ese campo.  
Lo agregué al modelo y a la migración porque, francamente, sin eso el requisito era imposible sin inventar magia burocrática.

## Requisitos

- Visual Studio 2022 o superior
- SDK .NET 8
- SQL Server Express 2022
- EF Core tools si quieres regenerar migraciones:
  - `dotnet tool install --global dotnet-ef`

## Configuración rápida

1. Abre la solución/proyecto en Visual Studio.
2. Revisa `appsettings.Development.json`.
3. Cambia la cadena de conexión si tu instancia no es `localhost\SQLEXPRESS`.
4. Cambia `Jwt:Key` por una clave real de al menos 32 caracteres.
5. Ejecuta la API.

## Primera ejecución

La aplicación hace esto al iniciar:

- aplica migraciones con `Database.Migrate()`
- inserta usuarios seed si la tabla `Usuarios` está vacía

## Usuarios seed

Todos usan la contraseña:

`Medicare2025!`

Usuarios:

- `cmendoza@clinica.mx` → médico
- `lvega@clinica.mx` → médico
- `rsanchez@clinica.mx` → médico
- `admin@clinica.mx` → admin
- `recepcion@clinica.mx` → recepcionista

## Swagger

En desarrollo:

- `http://localhost:5000/swagger`
- o `https://localhost:7001/swagger`

Para usar JWT en Swagger:

1. haz login en `/api/auth/login`
2. copia el token
3. usa **Authorize**
4. pega `Bearer {token}`

## CORS

Se toman los orígenes desde:

```json
"Cors": {
  "Origins": [
    "http://localhost:4200",
    "https://tudominio.com"
  ]
}
```

## IIS

Publica el proyecto y copia la salida al sitio de IIS. Ya va incluido `web.config`.

## Notas de diseño

- Las fechas de salida se envían como strings `YYYY-MM-DD` donde el contrato lo exige.
- El IMC se calcula en servidor.
- Los folios se generan en servidor.
- Las contraseñas usan BCrypt.
- Los endpoints devuelven `ApiResponse<T>`.

## Sobre notas y recetas firmadas

Había una contradicción fea en el prompt:

- el DTO trae `MedicoId`
- pero la firma debía salir del médico autenticado vía JWT
- y además `admin` también puede escribir

Para no dejar el sistema absurdo:
- si el usuario autenticado es `medico`, la firma sale de su propio JWT y su propio usuario
- si el usuario autenticado es `admin`, puede indicar `MedicoId` y se firma con ese médico si existe y tiene cédula

## Frontend Angular

Incluí guía de integración en:

- `docs/ANGULAR_INTEGRATION.md`

## Comandos útiles

```bash
dotnet restore
dotnet build
dotnet ef database update
dotnet run
```

## Deploy recomendado

1. `dotnet publish -c Release`
2. publicar en IIS
3. configurar `Jwt__Key` como variable de entorno en producción
4. apuntar Angular a la URL final del API
