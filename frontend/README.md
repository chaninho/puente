# Puente · Frontend

SPA en React 19 + TypeScript + Vite para la plataforma Puente.

## Desarrollo

```powershell
npm install
Copy-Item .env.example .env
npm run dev
```

Variables:

```env
VITE_API_URL=http://localhost:5080/api/v1
```

## Scripts

| Script | Descripción |
| --- | --- |
| `npm run dev` | Servidor de desarrollo con HMR en `http://localhost:5173` |
| `npm run build` | Verificación TypeScript + build de producción |
| `npm run preview` | Sirve el build en `http://localhost:4173` |
| `npm run test` | Vitest en modo watch |
| `npm run test:run` | Vitest una vez (CI) |
| `npm run lint` | Oxlint |

## Estructura

```text
src/
├─ components/   # UI kit, layout, guardas de ruta, componentes de dominio
├─ context/      # Autenticación (access token en memoria, refresh en sessionStorage)
├─ lib/          # Cliente API, tipos, formato, validaciones, tokens
└─ pages/        # Páginas públicas, auth, app, ofertas, estudiantes, conexiones, admin
```

## Seguridad de sesión

- El access token se mantiene solo en memoria.
- El refresh token se guarda en `sessionStorage` y rota en cada refresco.
- Ante un `401`, el cliente encola las peticiones y refresca la sesión una sola vez.
- Las descargas privadas (foto, certificado) se hacen con el token en la cabecera, nunca con URLs públicas.

## Pruebas

```powershell
npm run test:run
```

Las pruebas cubren validación local de RUT/teléfono, formateo de fechas/montos y almacenamiento de tokens.
