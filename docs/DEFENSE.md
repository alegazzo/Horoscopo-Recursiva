# Speech de Defensa — Horoscopo Challenge

**Para**: Entrevista técnica Recursiva S.R.L.  
**Stack**: .NET 10 · Angular 21 · SQL Server · Clean Architecture + DDD

---

## 1. Apertura — Qué construí y por qué así

> "El challenge pide una aplicación web con registro, login, dashboard de horóscopo y edición de perfil. Podría haberlo hecho en un proyecto MVC básico en un par de horas, pero lo encaré como si fuera el primer sprint de un producto real: con arquitectura que escala, decisiones técnicas justificadas y código que cualquier desarrollador del equipo pueda leer y extender sin que yo esté presente."

**En concreto construí:**
- Una API REST en .NET 10 con Clean Architecture + DDD
- Un SPA en Angular 21 (standalone, zoneless, signals)
- Base de datos SQL Server con EF Core 10 y ASP.NET Core Identity
- Integración con la API externa de horóscopo con caché en dos niveles

---

## 2. Recorrido de la aplicación

### Flujo completo del usuario

```
1. El usuario entra a /auth/register
   → Completa: username, email, fecha de nacimiento, password
   → El frontend llama POST /api/auth/register
   → El backend valida los Value Objects (Email, Username, BirthDate)
   → Identity hashea la password (PBKDF2)
   → Persiste en SQL Server (AspNetUsers)
   → Retorna 201 Created con UserDto

2. El usuario hace login en /auth/login
   → POST /api/auth/login → verifica password con UserManager
   → Genera JWT con claims: sub (userId), email, username
   → El frontend guarda el token en localStorage
   → Redirige a /dashboard

3. Dashboard (ruta protegida)
   → Angular authGuard verifica que el token existe
   → GET /api/dashboard con header Authorization: Bearer {token}
   → El backend extrae el userId del claim "sub"
   → Obtiene el User del repositorio
   → Calcula el ZodiacSign desde la fecha de nacimiento (lógica de dominio pura)
   → Calcula DaysUntilBirthday (0 si es hoy)
   → Busca el horóscopo: primero IMemoryCache, luego tabla HoroscopeCache en DB, último la API externa
   → Retorna DashboardDto: username, zodiacSign, daysUntilBirthday, horoscope, date

4. Perfil (/profile)
   → GET /api/profile → muestra datos del usuario
   → PUT /api/profile → actualiza email y fecha de nacimiento
   → El username NO aparece como campo editable (inmutable por diseño de dominio)
```

---

## 3. Decisiones de arquitectura

### 3.1 Clean Architecture + DDD — ¿Por qué?

**La pregunta esperada**: *"¿No es over-engineering para un CRUD de horóscopo?"*

**Mi respuesta**:

> "Es over-engineering si el objetivo es hacer el challenge más rápido. Pero el objetivo real es mostrar cómo trabajo. Clean Architecture me da tres ventajas concretas en este proyecto:
>
> 1. **Testabilidad**: Los handlers de Application se testean sin tocar la base de datos ni la API externa. Uso NSubstitute para mockear IUserRepository e IHoroscopeService. Tengo 84 tests que corren en menos de un segundo.
>
> 2. **La regla de dependencia es el norte**: Si alguien me pregunta 'dónde está la lógica de negocio', la respuesta es siempre 'en Domain'. Si me pregunta 'dónde se conecta con la API externa', es siempre 'en Infrastructure'. No hay que buscar.
>
> 3. **La capa de Infrastructure es reemplazable**: Si mañana SQL Server se cambia por PostgreSQL, o la API de horóscopo cambia su contrato, solo toco Infrastructure. Domain y Application no se enteran."

**Estructura de dependencias** (solo van hacia adentro):
```
Api → Infrastructure → Application → Domain
                   ↗
         (también Infrastructure → Domain)
```

### 3.2 Value Objects — ¿Qué son y por qué los usé?

**La pregunta esperada**: *"¿Qué es un Value Object?"*

> "Un Value Object es un objeto inmutable que se define por su valor, no por su identidad. En este proyecto tengo cuatro: `Email`, `Username`, `BirthDate` y `ZodiacSign`.
>
> El punto clave es que la validación ocurre en el momento de construcción, no después. Cuando llega un request de registro y llamo `Username.Create('ab')`, obtengo un `Result.Failure('Username must be between 3 and 50 characters')`. Nunca existe un Username inválido en mi dominio. No necesito guards en el handler, ni validaciones en el controller, ni annotations en un DTO. La entidad User nunca puede tener un estado inválido."

```csharp
// No puede existir un Username inválido en el dominio
var result = Username.Create("ab");
// result.IsSuccess == false, result.Error == "Username must be between 3 and 50 characters"
```

### 3.3 Result&lt;T&gt; — ¿Por qué no excepciones?

**La pregunta esperada**: *"¿Por qué no lanzar una excepción cuando algo falla?"*

> "Las excepciones son para condiciones excepcionales: red caída, disco lleno, null inesperado. Un email ya registrado no es una condición excepcional, es un flujo de negocio esperado.
>
> Con `Result<T>`, el tipo de retorno del handler me dice explícitamente que puede fallar. El compilador me obliga a manejar ambos casos. Si devuelvo `Result<UserDto>`, quien llama tiene que verificar `IsSuccess` antes de usar `.Value`. Es imposible olvidarse de manejar el error."

```csharp
// El flujo de negocio es explícito en el tipo de retorno
public async Task<Result<UserDto>> HandleAsync(RegisterUserCommand cmd, ...)
{
    if (await _userRepo.ExistsByEmailAsync(email)) 
        return Result<UserDto>.Failure("Email already registered."); // retorno normal
    
    // ... happy path
    return Result<UserDto>.Success(userDto);
}
```

### 3.4 CQRS + Custom IDispatcher — ¿Por qué no MediatR?

**La pregunta esperada**: *"¿Por qué no usaste MediatR?"*

> "Dos razones. La primera es técnica: en 2025, MediatR y AutoMapper pasaron a licencia comercial. Siguen siendo gratuitos para empresas con menos de 5 millones de dólares de facturación, pero en un proyecto productivo hay que rastrear ese umbral. Preferí evitar la discusión.
>
> La segunda razón es pedagógica: el Mediator es un patrón, no una librería. Mi implementación tiene 15 líneas y hace exactamente lo mismo: desacopla el controller del handler usando el service locator de .NET. Si mañana el equipo decide usar MediatR, el cambio es mínimo porque las interfaces son las mismas."

```csharp
// Solo 15 líneas. Resuelve el handler por tipo usando IServiceProvider.
public Task<TResponse> SendAsync<TResponse>(IRequest<TResponse> request, CancellationToken ct)
{
    var handlerType = typeof(IHandler<,>).MakeGenericType(request.GetType(), typeof(TResponse));
    dynamic handler = _sp.GetRequiredService(handlerType);
    return handler.HandleAsync((dynamic)request, ct);
}
```

---

## 4. La API externa — Problemas encontrados y soluciones

### 4.1 El campo `icon` está roto

**Hallazgo**: Al inspeccionar el repositorio de la API (`github.com/DerSarco/newastro`), el campo `icon` en la respuesta apunta a `http://127.0.0.1:5000/...` — localhost del servidor Flask de desarrollo. En producción ese URL no resuelve nada.

**Decisión**: No usar el campo `icon`. En el frontend, el signo zodiacal se muestra con emojis mapeados localmente en el componente.

> "Esto es algo que un senior siempre hace: no confiar ciegamente en un contrato externo. Lo inspeccioné antes de integrarlo."

### 4.2 El nombre del signo

**Hallazgo**: El ejemplo del PDF dice "Libra" (capitalizado). La API acepta el nombre en inglés con primera letra mayúscula.

**Solución**: El Value Object `ZodiacSign` tiene un método `ToApiString()` que devuelve el nombre en PascalCase inglés (`"Libra"`, `"Aries"`, etc.). La derivación del signo desde la fecha de nacimiento es lógica pura de dominio — sin llamadas externas.

### 4.3 Estrategia de caché (RF-9 del spec)

**El PDF dice**: *"minimizar las llamadas a la API de horóscopo cuando una misma solicitud va a generar el mismo resultado"*

**Lógica**: El horóscopo de un signo en una fecha dada es determinístico. `Aries` del `2026-06-30` en `es` siempre retorna lo mismo.

**Implementación — dos niveles**:
```
Request de dashboard
  ↓
IMemoryCache("horoscope:Aries:2026-06-30:es")
  → HIT: retorna en microsegundos
  → MISS ↓
HoroscopeCache tabla en DB (Sign + Date + Lang = UNIQUE)
  → HIT: recarga memoria, retorna
  → MISS ↓
POST https://newastro.vercel.app → guarda en DB + memoria → retorna
```

**TTL**: La entrada de IMemoryCache expira a medianoche UTC del día cacheado. La entrada de DB no tiene TTL — si la app se reinicia, la reconstruye desde DB sin llamar a la API.

> "El segundo usuario que pide el horóscopo del día paga cero llamadas a la API externa. El primer usuario paga una. Todos los siguientes pagan cero, incluso si la app se reinicia."

---

## 5. Auth — Decisiones de Identity + JWT

### Por qué ASP.NET Core Identity

> "Identity me da password hashing (PBKDF2 con salt), normalización de email y username, y toda la plomería de gestión de usuarios. No tiene sentido reinventarlo. Lo que sí hice fue separar el `AppUser` (Identity) del `User` de dominio. El dominio no sabe que Identity existe — esa es la frontera entre Domain e Infrastructure."

### Por qué JWT

> "La app tiene un SPA Angular que se comunica con una API REST. JWT es la elección natural para autenticación stateless. El token lleva los claims necesarios (userId, email, username), tiene expiración de 1 hora, y el frontend lo incluye en cada request via interceptor."

### Username inmutable — dos capas de defensa

1. **Dominio**: `User.UpdateProfile()` solo acepta `Email` y `BirthDate`. No hay parámetro para `Username`.
2. **Handler**: `UpdateProfileCommand` no incluye un campo `Username` en su definición. Incluso si alguien manda `username` en el body del PUT, el handler lo ignora porque el DTO no tiene esa propiedad.

> "Si un entrevistador envía manualmente `{"username": "hacker"}` al PUT /api/profile, el username no cambia. No por un if, sino porque arquitecturalmente no hay manera de que ese valor llegue al dominio."

---

## 6. Angular 21 — Decisiones de frontend

### Zoneless + Signals

> "Angular 21 usa `provideZonelessChangeDetection()` — la API fue estabilizada en Angular 20 (dejó de ser 'experimental'). Zone.js interceptaba todos los eventos asíncronos para disparar change detection — funciona, pero es mágico y difícil de debuggear. Con signals y change detection zoneless, el cambio de estado es explícito: cuando un signal cambia, solo se re-renderiza el componente que lo consume. Es más predecible, más performante, y el bundle es ~20kB más liviano sin Zone.js."

```typescript
// app.config.ts
provideZonelessChangeDetection()  // Angular 21 — no Zone.js

// En el componente: estado explícito con signals
dashboardData = signal<DashboardDto | null>(null);
isLoading = signal(true);
```

**Q: ¿Qué es Zone.js y por qué sacarlo?**
> "Zone.js es una librería que parchea todos los APIs asíncronos del browser (setTimeout, Promises, fetch) para saber cuándo Angular tiene que re-renderizar. Es efectivo pero invisible — hacía difícil debuggear loops de change detection. Con zoneless + signals, el re-render solo ocurre cuando un signal cambia de valor. Es el futuro de Angular."

### Standalone components

> "Sin NgModules. Cada componente declara sus propias dependencias en el array `imports`. Menos boilerplate, más composable, más fácil de lazy-load."

### Lazy loading

> "Todos los feature components se cargan con `loadComponent()` / `loadChildren()`. El bundle inicial es ~1.4MB pero los chunks de dashboard, profile, login y register se descargan solo cuando el usuario navega a esa ruta. Especialmente importante porque el usuario que entra por primera vez solo necesita login — no tiene sentido cargar el dashboard hasta que se autentica."

### JWT expiry handling

> "El `authInterceptor` funcional atrapa todos los 401 de la API. Si el token expiró en el servidor (después de 1 hora), el interceptor llama `auth.logout()` automáticamente — limpia localStorage, resetea el signal `currentUser` a null, y redirige a `/auth/login`. El usuario no queda 'colgado' en el dashboard con un token expirado."

```typescript
// authInterceptor: auto-logout en 401
return next(authedReq).pipe(
  catchError((err) => {
    if (err instanceof HttpErrorResponse && err.status === 401 && auth.isLoggedIn) {
      auth.logout(); // limpia state, redirige a /auth/login
    }
    return throwError(() => err);
  })
);
```

---

## 7. Preguntas frecuentes en entrevistas técnicas

**Q: ¿Qué es la Clean Architecture?**
> "Es un conjunto de reglas de dependencia: las capas internas no conocen a las externas. Domain no sabe que existe EF Core. Application no sabe que existe SQL Server. Esto permite testear el núcleo del negocio sin infraestructura."

**Q: ¿Qué es DDD?**
> "Domain-Driven Design es modelar el software alrededor del dominio del problema. En este caso, el dominio tiene entidades (User, HoroscopeCache), Value Objects (Email, ZodiacSign), y reglas de negocio (username inmutable, signo derivado de la fecha). El código refleja el lenguaje del negocio."

**Q: ¿Qué mejorarías en producción?**
> 1. JWT en httpOnly cookie en lugar de localStorage (protección XSS)
> 2. Refresh tokens para no forzar re-login cada hora
> 3. Redis como tercer nivel de caché para escalar horizontalmente
> 4. Rate limiting en los endpoints de auth (brute force)
> 5. Health checks (`/health`) para monitoreo
> 6. Structured logging con Serilog + correlationId por request

**Q: ¿Por qué no usaste FluentValidation?**
> "También cambió a licencia comercial en 2025. La validación en este proyecto ocurre en los Value Objects — si `Email.Create()` falla, el handler retorna el error sin llegar siquiera al repositorio. Es validación más temprana y sin dependencia externa."

**Q: ¿Cómo funciona el cache hit en el segundo request al dashboard?**
> "El handler `GetDashboardQueryHandler` delega a `IHoroscopeService.GetOrFetchAsync()`. Ese método primero revisa IMemoryCache con la clave `horoscope:Aries:2026-06-30:es`. Si está — retorna directo. No toca la DB, no llama a la API. El segundo request de cualquier usuario con signo Aries en el día de hoy tarda microsegundos."

**Q: ¿Por qué Shouldly en vez de xUnit puro?**
> "Los mensajes de error de Shouldly son más legibles. `result.Value.Username.ShouldBe('johndoe')` falla con 'johndoe should be johndoe but was null'. FluentAssertions haría lo mismo pero cambió a licencia comercial. Shouldly es MIT."

**Q: ¿Qué es un Aggregate Root?**
> "Es la entidad raíz de un aggregate — el punto de acceso único al grupo de objetos relacionados. En este dominio, `User` es el Aggregate Root. Accedés a su email o fecha de nacimiento a través del User, nunca directamente. El repositorio persiste y carga Users completos."

**Q: ¿Cómo manejarías múltiples idiomas en el horóscopo?**
> "La clave de caché incluye `lang`. Si el usuario elige 'en' vs 'es', son entradas separadas en DB. El frontend podría exponer un selector de idioma y mandarlo en el query string. El handler pasa el lang al `IHoroscopeService`, que genera la clave correcta."

---

## 7b. Tests de integración — detalles técnicos

### Setup: CustomWebApplicationFactory

> "Los tests de integración usan `WebApplicationFactory<Program>` de ASP.NET Core. Levanta el host completo en memoria, incluyendo middleware, DI, controllers y JWT. Reemplacé dos dependencias:"

**1. SQL Server → EF Core InMemory**

> "EF Core 8+ acumula configuraciones de provider en una colección interna de `IDbContextOptionsConfiguration<TContext>`. Si simplemente remuevo `DbContextOptions<AppDbContext>` y agrego InMemory, los dos providers quedan registrados y EF Core tira `InvalidOperationException`. La solución fue buscar la interfaz interna por reflexión y remover TODAS las configuraciones del provider anterior antes de agregar el nuevo."

```csharp
// Encuentra IDbContextOptionsConfiguration<AppDbContext> por reflexión
var configOpenGeneric = typeof(DbContext).Assembly.GetTypes()
    .FirstOrDefault(t => t.IsInterface && t.IsGenericTypeDefinition &&
                         t.Name.StartsWith("IDbContextOptionsConfiguration"));
// Remueve TODOS los descriptors del provider anterior
var configDescs = services.Where(d => d.ServiceType == configClosed).ToList();
```

**2. `IHoroscopeApiClient` → NSubstitute mock**

> "Remuevo el HTTP client tipado registrado por `AddHttpClient<IHoroscopeApiClient, NewAstroApiClient>()` y lo reemplazo con un singleton de NSubstitute. El mock devuelve siempre un horóscopo válido, sin hacer llamadas HTTP reales."

### El test estrella: cache hit

```csharp
[Fact]
public async Task GetDashboard_SecondIdenticalRequest_DoesNotCallExternalApiAgain()
{
    var token = await RegisterAndLoginAsync(client, birthDate: "1993-09-05"); // Virgo
    
    apiMock.ClearReceivedCalls(); // reset para no contar calls de otros tests
    
    await authedClient.GetAsync("/api/dashboard"); // Level 3: llama API externa
    await authedClient.GetAsync("/api/dashboard"); // Level 1: IMemoryCache hit, NO llama API
    
    apiMock.Received(1).GetHoroscopeAsync(...); // exactamente 1 llamada en total
}
```

> "Este test prueba el contrato más importante del sistema: que el caché funciona. Si alguien rompe `HoroscopeService.GetOrFetchAsync()` y elimina el check de `IMemoryCache`, este test falla. Es un test de regresión para el behavior de performance más crítico."

**Q: ¿Por qué SQLite InMemory vs EF Core InMemory?**
> "SQLite InMemory sería más fiel al SQL Server real (foreign keys, unique constraints). Pero en .NET 10, el paquete `SQLitePCLRaw.lib.e_sqlite3 2.1.11` tiene una vulnerabilidad CVE (GHSA-2m69-gcr7-jv3q) y con `TreatWarningsAsErrors=true`, el build falla. Dado que todos los escenarios del spec se testean sin necesitar constraints SQL reales, EF Core InMemory fue la opción pragmática."

---

## 8. Bugs encontrados en revisión final (y cómo los resolví)

> "Hice una pasada de revisión de toda la app antes de entregar. Estos son los bugs reales que encontré y corregí."

### Bug 1 — `accessToken` vs `token` (crítico)

**Síntoma**: El login completa el POST 200 pero el usuario queda sin token — nunca redirige al dashboard.

**Causa**: El backend serializa `TokenDto` con camelCase: `{ "accessToken": "..." }`. El modelo TypeScript del frontend tenía `{ token: string }` y el servicio leía `response.token`. `response.token` era `undefined`, por lo que `localStorage.setItem('auth_token', undefined)` guardaba literalmente la cadena `"undefined"`.

**Fix**:
```typescript
// api.models.ts
export interface TokenDto {
  accessToken: string;  // era: token: string
  expiresAt: string;
  user: UserDto;
}

// auth.service.ts
localStorage.setItem(TOKEN_KEY, response.accessToken);  // era: response.token
```

**Lección**: El contrato entre backend y frontend tiene que verificarse con los nombres reales de propiedades JSON, no con los nombres C#. Con `TreatWarningsAsErrors=true` en el backend y TypeScript en el frontend, el compilador no atrapa este tipo de mismatch en el contrato HTTP.

---

### Bug 2 — Timezone offset en `new Date("2026-06-30")` (UX)

**Síntoma**: En Argentina (UTC-3), la fecha del dashboard aparece un día antes ("domingo 29 de junio" en vez de "lunes 30 de junio").

**Causa**: `new Date("2026-06-30")` en JavaScript parsea la cadena ISO como UTC midnight (2026-06-30T00:00:00Z). Al convertir a hora local Argentina (UTC-3), son las 21:00 del 29 de junio — el día anterior.

**Fix**: Forzar parseo como hora local añadiendo `T12:00:00` (mediodía) — nunca cruzará a otro día por offset de timezone:
```typescript
// dashboard.component.ts y profile.component.ts
new Date(date + 'T12:00:00')  // era: new Date(date)
```

---

### Bug 3 — Puerto incorrecto en `environment.ts`

**Síntoma**: El frontend en dev apuntaba a `http://localhost:5000/api` pero el API de ASP.NET corre en el puerto `5101` (definido en `launchSettings.json`).

**Fix**: `environment.ts` → `apiUrl: 'http://localhost:5101/api'`

---

### Bug 4 — Content-Type en la llamada a la API externa (crítico)

**Síntoma**: El dashboard devuelve 503 "Horoscope service returned 400" aunque la API externa funciona si se llama directamente.

**Causa**: `PostAsJsonAsync()` de .NET envía el header `Content-Type: application/json; charset=utf-8`. La API de newastro.vercel.app rechaza el charset extra con HTTP 400. Llamadas desde PowerShell/Postman sin charset siempre funcionan.

**Fix**:
```csharp
// En vez de PostAsJsonAsync (agrega charset):
var body = JsonSerializer.Serialize(payload);
var httpContent = new StringContent(body, Encoding.UTF8);
// Forzar Content-Type sin charset:
httpContent.Headers.ContentType = new MediaTypeHeaderValue("application/json");
var response = await _httpClient.PostAsync(string.Empty, httpContent, ct);
```

**Lección**: Un contrato de API externa no solo es el JSON — también son los headers. Hay que testear la integración real, no solo la forma del payload. El mock en los tests pasaba porque `NSubstitute` acepta cualquier llamada; el bug solo apareció con la API real.

---

### Bug 5 — `tsconfig.app.json` sin `rootDir` explícito

**Síntoma**: VS Code mostraba error TS6059 — *"The common source directory of 'tsconfig.app.json' is './src'. The 'rootDir' setting must be explicitly set."*

**Fix**: `"rootDir": "src"` en `compilerOptions`. TypeScript lo infería correctamente pero lo requiere explícito para evitar ambigüedad en la estructura de output.

---

### Bug 6 — `BadRequest(Problem(...))` genera double-wrap (todos los errores de la API)

**Síntoma**: Todos los errores devueltos por la API llegaban al frontend como `{ value: { detail: "..." }, statusCode: 400, formatters: [] }` en vez de `{ detail: "...", status: 400 }`. El frontend leía `err.error.detail` que era `undefined`.

**Causa**: `Problem()` en `ControllerBase` ya devuelve un `ObjectResult` con `ProblemDetails` como value. Al pasar ese resultado a `BadRequest(Problem(...))`, se crea un `BadRequestObjectResult` con `Value = ObjectResult` — doble envoltorio. El serializer convertía el `ObjectResult` completo (incluyendo sus propiedades internas) en JSON.

**Fix**: Retornar `Problem()` directo en todos los controllers — ya tiene el status code correcto:
```csharp
// MAL — double-wrap
return BadRequest(Problem(detail: error, statusCode: 400));
return Conflict(Problem(detail: error, statusCode: 409));

// BIEN — Problem() ya es IActionResult con status correcto
return Problem(detail: error, statusCode: 400);
return Problem(detail: error, statusCode: 409);
```

**Lección**: `Problem()` en `ControllerBase` es ya el resultado final. Los métodos `BadRequest()`, `Conflict()`, etc. son helpers para devolver el `value` serializable — no para envolver otro `IActionResult`.

---

## 9. Mejoras de UX implementadas en la revisión

> "Además de corregir los bugs, agregué mejoras de experiencia de usuario que el spec no exige explícitamente pero que hacen la app más correcta."

### Validación de formularios por campo

El registro y el perfil mapean los errores del servidor al campo correcto mediante `mapServerError()`. La función hace `setErrors({ serverError: detail })` en el control exacto según palabras clave del mensaje:

```typescript
private mapServerError(detail: string): void {
  const d = detail.toLowerCase();
  if (d.includes('username')) {
    this.form.controls.username.setErrors({ serverError: detail }); // bajo el campo usuario
  } else if (d.includes('email')) {
    this.form.controls.email.setErrors({ serverError: detail });    // bajo el campo email
  } else if (d.includes('birth') || d.includes('age')) {
    this.form.controls.birthDate.setErrors({ serverError: detail }); // bajo la fecha
  } else if (d.includes('password')) {
    this.form.controls.password.setErrors({ serverError: detail }); // bajo la contraseña
  }
}
```

### Validación cross-field en el perfil

Si el usuario llena `newPassword` sin completar `currentPassword`, un validator de grupo lo atrapa antes de llamar a la API:

```typescript
const currentPasswordRequiredWhenNewPassword: ValidatorFn = (group) => {
  const newPassword = group.get('newPassword')?.value;
  const currentPassword = group.get('currentPassword')?.value;
  return (newPassword && !currentPassword) ? { currentPasswordRequired: true } : null;
};
```

### Fecha de nacimiento formateada

El subtítulo del perfil muestra "5 de septiembre de 1993" en vez del ISO raw "1993-09-05". El `T12:00:00` evita que el parseo UTC tire el día al anterior en timezone negativo:

```typescript
formatBirthDate(birthDate: string): string {
  return new Date(birthDate + 'T12:00:00').toLocaleDateString('es-AR', {
    day: 'numeric', month: 'long', year: 'numeric'
  });
}
```

---

## 10. Cierre

> "Lo que entregué no es solo el challenge resuelto — es una base de código que otro desarrollador puede clonar, leer en 10 minutos siguiendo la arquitectura, y extender sin miedo a romper algo. Los tests me lo garantizan. Las decisiones están documentadas en los ADRs para que nadie tenga que adivinar por qué se tomaron.
>
> Eso es lo que para mí significa entregar software profesional."

---

## 10. Referencias rápidas para la entrevista

| Pregunta | Ir a |
|----------|------|
| Dónde está la lógica de negocio | `src/Horoscopo.Domain/` |
| Dónde está la validación | `Domain/ValueObjects/*.cs` |
| Cómo funciona el caché | `Infrastructure/Services/HoroscopeService.cs` |
| Por qué no MediatR | `docs/adr/0005-custom-mediator.md` |
| Por qué no AutoMapper | `docs/adr/0004-library-choices.md` |
| La regla de Username inmutable | `Domain/Entities/User.cs` → `UpdateProfile()` |
| El cálculo de signo zodiacal | `Domain/ValueObjects/ZodiacSign.cs` → `FromBirthDate()` |
| El flujo completo de auth | `docs/adr/0002-identity-jwt-auth.md` |
