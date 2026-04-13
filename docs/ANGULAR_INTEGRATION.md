# Integración del frontend Angular 17 con MediCare.API

No tengo tu proyecto Angular montado aquí, así que no pude editarlo directamente. Qué sorpresa, no soy clarividente.  
Te dejo los cambios exactos para reemplazar el `DataService` mock por llamadas reales al backend.

## environment.ts

```ts
export const environment = {
  production: false,
  apiUrl: 'http://localhost:5000/api'
};
```

## Interceptor JWT

Crear: `src/app/core/interceptors/auth.interceptor.ts`

```ts
import { HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { Router } from '@angular/router';
import { catchError, throwError } from 'rxjs';

export const authInterceptor: HttpInterceptorFn = (req, next) => {
  const router = inject(Router);
  const token = localStorage.getItem('medicare_token');

  const authReq = token
    ? req.clone({
        setHeaders: {
          Authorization: `Bearer ${token}`
        }
      })
    : req;

  return next(authReq).pipe(
    catchError((err) => {
      if (err.status === 401) {
        localStorage.removeItem('medicare_token');
        router.navigate(['/login']);
      }
      return throwError(() => err);
    })
  );
};
```

Registrar en `app.config.ts` o donde proveas `HttpClient`:

```ts
import { ApplicationConfig } from '@angular/core';
import { provideRouter } from '@angular/router';
import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { authInterceptor } from './core/interceptors/auth.interceptor';

export const appConfig: ApplicationConfig = {
  providers: [
    provideRouter(routes),
    provideHttpClient(withInterceptors([authInterceptor]))
  ]
};
```

## ApiResponse esperado

Todos los endpoints devuelven:

```ts
export interface ApiResponse<T> {
  success: boolean;
  data: T | null;
  message: string | null;
}
```

## Modelos útiles

```ts
export interface PagedResult<T> {
  items: T[];
  total: number;
  page: number;
  pageSize: number;
}
```

## ApiService base

```ts
import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable, map } from 'rxjs';
import { environment } from '../../environments/environment';

export interface ApiResponse<T> {
  success: boolean;
  data: T | null;
  message: string | null;
}

@Injectable({ providedIn: 'root' })
export class ApiService {
  private http = inject(HttpClient);
  private baseUrl = environment.apiUrl;

  get<T>(path: string, params?: Record<string, string | number | undefined>): Observable<T> {
    return this.http.get<ApiResponse<T>>(`${this.baseUrl}${path}`, { params: this.cleanParams(params) as any })
      .pipe(map(res => {
        if (!res.success || res.data === null) throw new Error(res.message ?? 'Error en API');
        return res.data;
      }));
  }

  post<T>(path: string, body: unknown): Observable<T> {
    return this.http.post<ApiResponse<T>>(`${this.baseUrl}${path}`, body)
      .pipe(map(res => {
        if (!res.success || res.data === null) throw new Error(res.message ?? 'Error en API');
        return res.data;
      }));
  }

  put<T>(path: string, body: unknown): Observable<T> {
    return this.http.put<ApiResponse<T>>(`${this.baseUrl}${path}`, body)
      .pipe(map(res => {
        if (!res.success || res.data === null) throw new Error(res.message ?? 'Error en API');
        return res.data;
      }));
  }

  patch<T>(path: string, body: unknown): Observable<T> {
    return this.http.patch<ApiResponse<T>>(`${this.baseUrl}${path}`, body)
      .pipe(map(res => {
        if (!res.success || res.data === null) throw new Error(res.message ?? 'Error en API');
        return res.data;
      }));
  }

  delete<T>(path: string): Observable<T> {
    return this.http.delete<ApiResponse<T>>(`${this.baseUrl}${path}`)
      .pipe(map(res => {
        if (!res.success) throw new Error(res.message ?? 'Error en API');
        return res.data as T;
      }));
  }

  private cleanParams(params?: Record<string, string | number | undefined>) {
    if (!params) return undefined;
    return Object.fromEntries(
      Object.entries(params).filter(([, value]) => value !== undefined && value !== null && value !== '')
    );
  }
}
```

## Mapeo de métodos mock a API real

| Mock actual | Endpoint |
|---|---|
| `getCitasFecha(fecha?)` | `GET /api/citas?fecha=YYYY-MM-DD` |
| `getPaciente(id)` | `GET /api/pacientes/{id}` |
| `getExpediente(id)` | `GET /api/expedientes/{id}` |
| `svc.pacientes` | `GET /api/pacientes` |
| `svc.medicos` | `GET /api/medicos` |
| `svc.citas.unshift(c)` | `POST /api/citas` |
| `cambiarEstado(c, estado)` | `PATCH /api/citas/{id}/estado` |
| `guardarNota()` | `POST /api/expedientes/{id}/notas` |
| `guardarReceta()` | `POST /api/expedientes/{id}/recetas` |

## AuthService Angular

```ts
import { Injectable, inject } from '@angular/core';
import { BehaviorSubject, tap } from 'rxjs';
import { ApiService } from './api.service';

export interface Usuario {
  id: number;
  nombre: string;
  apellidos: string;
  nombreCompleto: string;
  email: string;
  rol: 'admin' | 'medico' | 'recepcionista';
  especialidad?: string | null;
  cedula?: string | null;
}

export interface LoginResponse {
  token: string;
  usuario: Usuario;
  expiresAt: string;
}

@Injectable({ providedIn: 'root' })
export class AuthService {
  private api = inject(ApiService);
  private _usuario = new BehaviorSubject<Usuario | null>(this.readStoredUser());

  usuario$ = this._usuario.asObservable();

  login(email: string, password: string) {
    return this.api.post<LoginResponse>('/auth/login', { email, password }).pipe(
      tap(res => {
        localStorage.setItem('medicare_token', res.token);
        localStorage.setItem('medicare_user', JSON.stringify(res.usuario));
        this._usuario.next(res.usuario);
      })
    );
  }

  logout() {
    localStorage.removeItem('medicare_token');
    localStorage.removeItem('medicare_user');
    this._usuario.next(null);
  }

  private readStoredUser(): Usuario | null {
    const raw = localStorage.getItem('medicare_user');
    return raw ? JSON.parse(raw) : null;
  }
}
```

## Guard de rutas

```ts
import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';

export const authGuard: CanActivateFn = () => {
  const router = inject(Router);
  const token = localStorage.getItem('medicare_token');

  if (!token) {
    router.navigate(['/login']);
    return false;
  }

  return true;
};
```

## Login standalone component

Flujo:

1. `POST /api/auth/login`
2. guardar token en `localStorage('medicare_token')`
3. guardar usuario en `AuthService`
4. redirigir a `/dashboard`

## Ejemplos de llamadas

### Obtener pacientes paginados

```ts
this.api.get<PagedResult<PacienteListDTO>>('/pacientes', {
  q: this.search,
  sexo: this.filtroSexo,
  page: 1,
  pageSize: 20
}).subscribe(...)
```

### Crear cita

```ts
this.api.post<CitaDTO>('/citas', {
  pacienteId: 1,
  medicoId: 2,
  fecha: '2026-04-09',
  hora: '10:30',
  duracionMin: 30,
  motivo: 'Dolor abdominal',
  tipo: 'consulta'
}).subscribe(...)
```

### Cambiar estado de cita

```ts
this.api.patch<CitaDTO>(`/citas/${id}/estado`, {
  estado: 'confirmada'
}).subscribe(...)
```

### Guardar nota SOAP

```ts
this.api.post<NotaEvolucionDTO>(`/expedientes/${pacienteId}/notas`, {
  medicoId: 1,
  citaId: 12,
  motivoConsulta: 'Cefalea',
  exploracionFisica: 'Paciente orientado, sin datos de alarma',
  diagnostico: 'Cefalea tensional',
  plan: 'Paracetamol y vigilancia',
  peso: 75,
  talla: 170,
  temperatura: 36.7,
  tensionArterial: '120/80',
  frecuenciaCardiaca: 78,
  frecuenciaRespiratoria: 18,
  saturacionO2: 98
}).subscribe(...)
```

### Guardar receta

```ts
this.api.post<RecetaDTO>(`/expedientes/${pacienteId}/recetas`, {
  medicoId: 1,
  citaId: 12,
  diagnostico: 'Faringitis',
  indicaciones: 'Tomar abundantes líquidos',
  medicamentos: [
    {
      nombre: 'Amoxicilina',
      presentacion: 'Tabletas 500 mg',
      dosis: '1 tableta cada 8 horas',
      duracion: '7 días',
      cantidad: 21,
      viaAdministracion: 'Oral'
    }
  ]
}).subscribe(...)
```
