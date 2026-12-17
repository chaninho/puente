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
- Las evaluaciones se habilitan según el estado y los plazos de la conexión.

### Reputación

- Cada evaluador deja un puntaje y una etiqueta por conexión.
- Las etiquetas pueden ser positivas o negativas.
- Existen umbrales configurables de advertencia, suspensión y bloqueo.
- Las etiquetas de revisión permiten derivar cuentas al panel de administración.

### Administración

- Catálogos de instituciones, carreras, comunas, habilidades, idiomas y etiquetas.
- Regiones fijas y comunas administrables.
- Configuración de umbrales y plazos.
- Revisión de cuentas sospechosas.
- Consulta de ofertas abiertas y cerradas.

## Monetización

El modelo del proyecto es que **el estudiante paga por conexión y el empleador nunca paga**.

Propuesta futura, configurable y sujeta a validación:

- 10 cupos gratuitos iniciales.
- 5 cupos gratuitos mensuales.
- Suscripción mensual.
- Pack de conexiones adicionales.

El modelo es una propuesta sujeta a validación legal y aprobación por parte de los patrocinadores, totalmente flexible. En el prototipo los cupos están deshabilitados: las conexiones son ilimitadas y no se realizan cobros. Stripe queda preparado como proveedor de gestión de pagos, pero desactivado.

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

- Cupos y cobros deshabilitados.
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

## Pruebas

```text
Backend: 66 pruebas
Frontend: 33 pruebas
```

También existe integración continua con GitHub Actions para build y pruebas.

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
