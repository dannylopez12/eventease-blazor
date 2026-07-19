# EventEase — Registro de eventos y control de asistencia en Blazor WebAssembly

Aplicación Blazor WebAssembly (.NET 10) para inscribir participantes a eventos y
llevar el control de asistencia en tiempo real.

**Demo:** https://dannylopez12.github.io/eventease-blazor/

## Funcionalidades

| Requisito | Implementación |
|---|---|
| Formulario de registro con validación | `Pages/Register.razor` — `EditForm` + `DataAnnotationsValidator` sobre `Models/Attendee.cs` |
| Gestión de estado de sesión | `Services/SessionState.cs` — sesión en memoria, persistida en `localStorage`, con caducidad por inactividad (30 min) |
| Rastreador de asistencia | `Pages/AttendanceTracker.razor` + `Services/AttendanceService.cs` — check-in / check-out y estadísticas por evento |

### Validación del formulario

- Nombre obligatorio, entre 3 y 60 caracteres.
- Correo electrónico obligatorio y con formato válido.
- Teléfono opcional; si se captura, debe tener entre 7 y 20 dígitos.
- Evento obligatorio.
- Aceptación de términos obligatoria.
- Reglas de negocio en el servicio: evento existente, sin correos duplicados por
  evento y respeto del cupo máximo.

La validación se aplica **dos veces**: en el formulario (retroalimentación inmediata)
y dentro de `AttendanceService.Register`, para que el servicio sea confiable aunque
se invoque desde otro punto de la app.

### Continuidad de la sesión

`SessionState` guarda la sesión en `localStorage`. Al recargar la página,
`MainLayout` llama a `InitializeAsync()` y la restaura. Cada acción del rastreador
llama a `TouchAsync()`, que renueva la marca de actividad. Si pasan más de 30
minutos sin actividad, la sesión caduca y se limpia el almacenamiento. Los datos
corruptos en `localStorage` se descartan sin romper la aplicación.

## Ejecutar

```bash
dotnet run --project EventEase
```

## Pruebas

```bash
dotnet test
```

33 pruebas en tres archivos:

- `RegistrationTests.cs` — casos válidos, cada regla de validación por separado,
  duplicados, cupo lleno y normalización de datos.
- `SessionStateTests.cs` — inicio y cierre de sesión, supervivencia a una recarga,
  caducidad por inactividad, renovación con `Touch` y tolerancia a datos corruptos.
- `AttendanceTests.cs` — check-in, check-out, ids desconocidos, estadísticas,
  aislamiento entre eventos, persistencia y notificaciones a la UI.

Los servicios reciben `IBrowserStorage` y `TimeProvider` por inyección, así que las
pruebas usan un almacenamiento en memoria y un reloj controlable: no requieren
navegador ni esperas reales.

## Rendimiento y fiabilidad

- Sin dependencias externas más allá del runtime de Blazor y Bootstrap; se
  eliminaron `HttpClient`, las páginas de plantilla (`Counter`, `Weather`) y sus
  datos de ejemplo.
- La UI se actualiza por eventos (`OnChange`) en lugar de sondeo; los componentes
  se dan de baja en `Dispose()` para evitar fugas de memoria.
- `@key` en las filas de la tabla para que Blazor reutilice el DOM al re-renderizar.
- El botón de envío se deshabilita durante el guardado para evitar registros dobles.

## Despliegue

`.github/workflows/deploy.yml` ejecuta las pruebas, publica el proyecto, ajusta el
`<base href>` para GitHub Pages, agrega el fallback SPA (`404.html`) y `.nojekyll`,
y despliega a GitHub Pages en cada push a `main`.

## Cómo ayudó la asistencia de IA en cada paso

| Paso | Aportación de la IA |
|---|---|
| Estructura del proyecto | Propuso Blazor WebAssembly standalone en vez de Blazor Server, por ser desplegable como sitio estático en GitHub Pages. |
| Formulario de registro | Generó el modelo con anotaciones de datos y el `EditForm` completo con `ValidationMessage` por campo; sugirió el patrón `[Range(typeof(bool), "true", "true")]` para exigir la aceptación de términos. |
| Gestión de estado | Recomendó extraer `IBrowserStorage` y usar `TimeProvider` en lugar de `DateTime.Now`, lo que hizo comprobable la caducidad de sesión sin esperas reales. |
| Rastreador de asistencia | Escribió la lógica de check-in / check-out con guardas contra dobles marcados y el cálculo de estadísticas por evento. |
| Pruebas | Generó los 33 casos, incluidos los límites que no eran evidentes: correo duplicado con distinta capitalización, cupo lleno, check-out sin check-in previo y JSON corrupto en `localStorage`. |
| Optimización | Detectó el `HttpClient` registrado y nunca usado, las páginas de plantilla sobrantes y los `@using` innecesarios; sugirió `@key` en la tabla y la baja de suscripciones en `Dispose()`. |
| Despliegue | Redactó el workflow de GitHub Actions, incluido el ajuste del `<base href>` y el `404.html`, que son los dos fallos habituales al publicar Blazor WASM en Pages. |
