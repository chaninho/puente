# Puente

Puente es una plataforma que conecta estudiantes de educación superior con empleadores que buscan talento para trabajos puntuales o fijos.

Los estudiantes publican su perfil, disponibilidad y habilidades. Los empleadores publican ofertas o envían invitaciones directas. La plataforma protege los datos de contacto hasta que existe una conexión concreta, aplica plazos para responder y construye reputación mediante evaluaciones y etiquetas.

## Arquitectura

```text
Vercel (React SPA)
        │ HTTPS / JWT
        ▼
Render (ASP.NET Core API)
   ├─ PostgreSQL 17 (Render)
   ├─ Cloudflare R2 (foto y certificado)
   └─ IEmailSender
        ├─ Log (desarrollo y demo)
        └─ SendGrid (producción prevista)
```

| Capa | Tecnología |
| --- | --- |
| Backend | .NET 10, ASP.NET Core, EF Core 10, Npgsql, Identity, JWT |
| Frontend | React 19, TypeScript, Vite, Tailwind CSS, TanStack Query |
| Base de datos | PostgreSQL 17 |
| Archivos | Cloudflare R2, bucket privado |
| Correo | Log en demo; SendGrid integrado para producción |
| Despliegue | Render (API + PostgreSQL), Vercel (frontend) |
| CI/CD | GitHub Actions (build y pruebas) + auto-deploy en Render y Vercel desde `main` |
| Pruebas | xUnit + Vitest |

## Roles y flujo principal

1. El estudiante se registra con un correo de su institución y publica su perfil.
2. El empleador se registra, publica ofertas o invita directamente a un estudiante.
3. El estudiante postula a una oferta o responde una invitación.
4. Cuando el empleador selecciona una postulación, se crea una conexión y se revelan los datos de contacto del estudiante.
5. Las partes confirman contacto y acuerdo, y luego se habilitan las evaluaciones.
6. La reputación se actualiza con el puntaje y la etiqueta de cada evaluador.

## Lógica de negocio

### Registro y verificación

- Los estudiantes deben usar un correo de un dominio institucional registrado.
- Los empleadores validan RUT chileno y teléfono.
- La verificación de correo con código de 6 dígitos es opcional.
- El estudiante puede verificar su condición desde su perfil con un código enviado a su correo institucional.
- El certificado de alumno regular queda disponible para el empleador después de la conexión.

### Perfiles y privacidad

- El perfil público muestra nombre, inicial del apellido, institución, carrera, comuna, habilidades, idiomas, disponibilidad y reputación.
- El correo, teléfono, foto y certificado del estudiante se revelan solo después de una conexión aceptada.
- El empleador nunca revela su correo ni teléfono al estudiante.
- El empleador puede revisar el certificado y el folio, pero la validación de matrícula es responsabilidad suya.
- Los campos de texto público (título y descripción de oferta, presentación, folio y nombres de empresa) rechazan correos, teléfonos, enlaces y redes sociales para evitar filtrar datos de contacto antes de la conexión.

### Ofertas y postulaciones

- Una oferta indica habilidades, carreras afines, comuna, fechas del servicio y disponibilidad.
- Las ofertas pueden ser puntuales o fijas.
- Las ofertas puntuales pueden ser de un solo día o de un período, con una cantidad opcional de días de trabajo.
- El horario puede ser fijo o flexible.
- La descripción de la oferta no admite números.
- El pago se publica redondeado a miles y con un máximo de $99.999.999.
- Solo puede seleccionarse un estudiante por oferta.
- Al aceptar una postulación se crea la conexión, se cierra la oferta y se rechazan automáticamente las demás postulaciones.
- Las invitaciones directas requieren que el estudiante acepte la propuesta.

### Conexiones

- Estados: **En curso**, **Concretada** y **Sin respuesta**.
- Existen plazos para confirmar contacto, acuerdo y evaluación.
- Una conexión sin respuesta puede cerrarse automáticamente.
- En invitaciones directas, el estudiante puede confirmar contacto según el tiempo indicado por el empleador (contado desde la aceptación); en ofertas se usa la fecha de inicio del trabajo o el plazo configurado.
- Las evaluaciones se habilitan al término de la oferta o, si no hay fecha de término (invitación directa u oferta indefinida), tras `Calificacion.EsperaDias` (7 días por defecto). La ventana para calificar es `Calificacion.VentanaDias` (7 días por defecto).

### Reputación

- Cada evaluador deja un puntaje y una etiqueta por conexión.
- Las etiquetas pueden ser positivas o negativas.
- Existen umbrales configurables de advertencia, suspensión y bloqueo.
- Las etiquetas de revisión permiten derivar cuentas al panel de administración.

### Administración

- Catálogos de instituciones, carreras, comunas, habilidades, idiomas y etiquetas.
- Regiones fijas y comunas administrables.
- Configuración de umbrales, plazos y habilitación de evaluación.
- Configuración visual de monetización y cupos (aún sin aplicar límites ni cobros reales).
- Revisión de cuentas sospechosas.
- Consulta de ofertas abiertas y cerradas.

## Monetización

El modelo del proyecto es que **el estudiante paga por conexión y el empleador nunca paga**.

Propuesta futura, configurable y sujeta a validación:

- 10 cupos gratuitos iniciales.
- 5 cupos gratuitos mensuales.
- Suscripción mensual.
- Pack de conexiones adicionales.

El modelo es una propuesta sujeta a validación legal y aprobación por parte de los patrocinadores, totalmente flexible. En el prototipo los cupos están deshabilitados: las conexiones son ilimitadas y no se realizan cobros. El panel de administración ya permite configurar visualmente la habilitación de cupos, cantidades y precios referenciales, pero esos valores aún no se conectan con límites ni pagos. Stripe queda preparado como proveedor de gestión de pagos, pero desactivado.

## Demo

La URL de la demo se comparte por correo.

| Rol | Correo | Contraseña |
| --- | --- | --- |
| Estudiante | `estudiante@udec.cl` | `Demo1234!` |
| Estudiante 2 | `estudiante2@ubiobio.cl` | `Demo1234!` |
| Empleador | `empleador@cafebiobio.cl` | `Demo1234!` |
| Empleador 2 | `rodrigo@puente.cl` | `Demo1234!` |
| Administrador | `admin@puente.cl` | `Admin1234!` |

La demo incluye 1.000 ofertas ficticias y cuentas de prueba. Las cuentas demo inician sin conexiones ni reputación; el botón **Restaurar cuentas demo** restablece las claves y deja sus conexiones, invitaciones y postulaciones en cero. No contiene ofertas laborales reales.

La API está en el plan gratuito de Render: la primera carga puede demorar cerca de un minuto. Si no responde al primer intento, espera y recarga.

La demo no envía correos reales. Los códigos de verificación y recuperación se muestran en un modal de demostración.

## Alcance del prototipo

- Cupos y cobros deshabilitados (solo configuración visual en administración).
- Sin pagos reales.
- Correo en modo demostración.
- Archivos persistidos en Cloudflare R2.
- Datos y cuentas de demostración generados automáticamente.

## Post-MVP y pendientes

- App móvil Android con React Native y notificaciones push con Firebase.
- Activación de cupos, suscripción, packs y cobros mediante Stripe, proveedor de gestión de pagos. El modelo requiere validación legal.
- Validación automática de identidad de empleadores y empresas mediante proveedores externos de identidad y el SII.
- Contratar un plan de SendGrid para el envío real de correos:
  - verificación del correo institucional;
  - verificación de la condición de estudiante;
  - recuperación de contraseña.

  En la demo los códigos se muestran directamente en pantalla.
- La validación de matrícula y certificado es manual; podría mejorarse mediante convenios oficiales con instituciones.
- Operación de demo en planes gratuitos: Render puede dormir y PostgreSQL vence a los 30 días.
- Revisión legal del cobro al estudiante y del tratamiento de datos.

## Despliegue

- **API:** Render, contenedor Docker, migración y seed automáticos al iniciar.
- **Base de datos:** PostgreSQL en Render.
- **Frontend:** Vercel.
- **Archivos:** Cloudflare R2.
- **HTTPS:** provisto por Render y Vercel.
- **CI:** GitHub Actions ejecuta build y pruebas de backend y frontend en cada push a `main`/`develop` y en pull requests.
- **CD:** Render y Vercel despliegan automáticamente al integrar cambios en `main`.

## Buenas prácticas

- **Separación en capas y monolito modular:** frontend SPA, API con la lógica de negocio y PostgreSQL/R2 como capa de datos; el navegador nunca accede directo a la base.
- **DTOs:** la API arma respuestas específicas por rol y no expone entidades completas ni campos privados.
- **Validación en backend:** DataAnnotations y validadores propios (RUT, teléfono, nombres, datos de contacto) porque el frontend se puede saltar.
- **Autorización por rol y por recurso:** políticas por rol y validación de pertenencia en los servicios para evitar acceso a recursos de otros usuarios.
- **Privacidad del contacto:** los datos del estudiante se revelan solo tras una conexión y los textos públicos rechazan datos de contacto.
- **Secretos fuera del repositorio:** `appsettings.Development.json` y `.env` están ignorados; en despliegue se usan variables de entorno.
- **Migraciones versionadas y seed idempotente:** EF Core aplica migraciones al iniciar y el seed crea solo lo que falta.
- **Reglas configurables:** plazos, umbrales y catálogos se administran desde el panel sin recompilar.
- **Transacciones:** las operaciones críticas (como seleccionar un postulante o restaurar la demo) mantienen consistencia ante errores.
- **Pruebas y CI/CD:** 155 pruebas automatizadas (incluye autenticación y autorización por rol) y ejecución en GitHub Actions antes del despliegue automático.

## Pruebas

```text
Backend: 122 pruebas (xUnit, incluye autenticación y autorización por rol)
Frontend: 33 pruebas (Vitest)
Total: 155 pruebas
```

La integración continua con GitHub Actions ejecuta build y pruebas en cada push y pull request.

## Desarrollo local

Requisitos: .NET SDK 10, Node.js 22+, PostgreSQL 17.

La configuración local vive en `backend/src/Puente.Api/appsettings.Development.json`, ignorado por Git. Para levantar:

```powershell
dotnet run --project backend/src/Puente.Api --launch-profile http
cd frontend
npm install
npm run dev
```

## Documentación

- Guía de evaluación y flujos de prueba: [GUIA-PRUEBAS-USUARIO.md](GUIA-PRUEBAS-USUARIO.md)
