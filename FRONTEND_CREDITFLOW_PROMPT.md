# Prompt para desarrollar el frontend React de CreditFlow

Desarrolla un frontend completo, profesional y funcional para el CRM **CreditFlow** utilizando **React, TypeScript y Vite**.

El backend está desarrollado con **.NET 10, ASP.NET Core Web API, Entity Framework Core y SQL Server**. El frontend debe comunicarse exclusivamente con la API HTTP. **Nunca debe conectarse directamente a SQL Server**. Todas las operaciones sobre la base de datos deben realizarse mediante los endpoints existentes del backend.

## Objetivo

Construir una aplicación empresarial que permita:

- Autenticar usuarios.
- Gestionar sesiones JWT.
- Aplicar roles y permisos.
- Administrar clientes.
- Administrar productos crediticios.
- Gestionar préstamos.
- Consultar cuotas.
- Registrar y consultar pagos.
- Gestionar cobranzas.
- Consultar reportes.
- Consultar notificaciones y configuraciones.
- Manejar validaciones, errores, carga, estados vacíos y respuestas de la API.
- Interactuar con todos los endpoints disponibles del backend.
- Funcionar correctamente en escritorio, tablet y móvil.

## 1. Inspección obligatoria del backend

Antes de escribir componentes, inspecciona el repositorio completo y documenta:

1. Todos los controladores.
2. Todos los endpoints disponibles.
3. Métodos HTTP y rutas.
4. Parámetros de ruta, query string y body.
5. DTOs de entrada y salida.
6. Reglas de validación.
7. Códigos de error de negocio.
8. Requisitos de autenticación.
9. Políticas de autorización.
10. Roles disponibles.
11. Formato de los tokens JWT.
12. Endpoint de refresh o revocación de tokens.
13. Especificación Swagger/OpenAPI.
14. Paginación, filtros, búsqueda y ordenamiento.
15. Respuestas HTTP esperadas.
16. Estado de las migraciones de Entity Framework.

No inventes endpoints, propiedades, roles ni respuestas. Usa los controladores, DTOs y Swagger como fuente de verdad.

Genera antes de implementar:

- `ENDPOINTS.md` con el inventario de endpoints.
- `PERMISSIONS_MATRIX.md` con la matriz de roles y permisos.

## 2. Tecnologías

Utiliza:

- React.
- TypeScript estricto.
- Vite.
- React Router.
- TanStack Query.
- Axios.
- React Hook Form.
- Zod.
- Material UI, Ant Design o Tailwind CSS.
- Recharts, Nivo o equivalente para gráficos.
- ESLint.
- Prettier.
- Vitest.
- React Testing Library.
- MSW para simular la API en pruebas.

## 3. Estructura recomendada

```text
src/
├── app/
│   ├── App.tsx
│   ├── router.tsx
│   └── providers.tsx
├── components/
│   ├── common/
│   ├── layout/
│   ├── forms/
│   ├── tables/
│   ├── modals/
│   └── charts/
├── config/
│   ├── env.ts
│   └── permissions.ts
├── features/
│   ├── auth/
│   ├── clients/
│   ├── loan-products/
│   ├── loans/
│   ├── installments/
│   ├── payments/
│   ├── collections/
│   ├── reports/
│   ├── notifications/
│   └── settings/
├── hooks/
├── layouts/
├── lib/
│   ├── axios.ts
│   ├── queryClient.ts
│   └── storage.ts
├── services/
├── types/
├── utils/
└── main.tsx
```

Cada módulo debe separar sus páginas, componentes, hooks, esquemas, tipos y servicios API.

## 4. Variables de entorno

Crea:

```text
.env
.env.development
.env.production
.env.example
```

Utiliza variables como:

```env
VITE_API_URL=https://localhost:5001
VITE_API_PREFIX=/api
VITE_APP_NAME=CreditFlow
```

No escribas URLs directamente dentro de los componentes y nunca incluyas secretos reales.

## 5. Cliente HTTP

Configura una instancia centralizada de Axios que:

- Use `VITE_API_URL` y `VITE_API_PREFIX`.
- Envíe el token JWT en `Authorization: Bearer <token>`.
- Configure `Content-Type`.
- Soporte cancelación de solicitudes.
- Gestione respuestas `401`.
- Renueve el token si existe un endpoint de refresh.
- Evite múltiples renovaciones simultáneas.
- Limpie la sesión cuando el refresh falle.
- Redirija al login cuando la sesión expire.
- Normalice los errores de la API.
- No muestre tokens en consola.

Usa un error común similar a:

```ts
export interface ApiError {
  status: number;
  code?: string;
  message: string;
  details?: Record<string, string[]>;
  traceId?: string;
}
```

## 6. Autenticación y autorización

Implementa:

- Login.
- Logout.
- Persistencia segura de sesión.
- Usuario autenticado actual.
- Expiración del token.
- Refresh token cuando la API lo soporte.
- Rutas protegidas.
- Redirección a login.
- Redirección posterior a la ruta original.
- Ocultamiento de acciones según permisos.
- Pantalla 403.

Si el backend utiliza refresh tokens mediante cookies HttpOnly, utiliza `withCredentials: true` y no almacenes esos tokens manualmente.

Crea componentes como:

```tsx
<RequirePermission permission="CanManageCredits">
  <CreditAction />
</RequirePermission>
```

El frontend solo mejora la experiencia. La autorización real siempre debe permanecer en el backend.

## 7. Layout y navegación

Crea un layout empresarial con:

- Sidebar responsive.
- Menú por módulos.
- Barra superior.
- Usuario y rol actual.
- Menú de perfil.
- Cerrar sesión.
- Tema claro/oscuro.
- Breadcrumbs.
- Notificaciones.
- Menú colapsable.

Usa únicamente rutas respaldadas por la API real. Como referencia, verifica si existen módulos equivalentes a:

```text
/dashboard
/clients
/loan-products
/loans
/installments
/payments
/collections
/reports
/notifications
/settings
/profile
```

## 8. Dashboard

Consume la API real para mostrar, cuando existan endpoints equivalentes:

- Total de clientes.
- Clientes activos.
- Total desembolsado.
- Cartera vigente.
- Cartera vencida.
- Pagos del período.
- Préstamos activos.
- Préstamos vencidos.
- Promesas de pago pendientes.
- Riesgo de clientes.
- Estado de préstamos.
- Evolución de pagos y mora.
- Actividad reciente.

Cada indicador debe manejar carga, error, estado vacío, fecha de actualización y reintento.

No uses datos falsos en producción.

## 9. Clientes

Implementa todos los endpoints reales relacionados con clientes.

### Listado

Incluye:

- Tabla responsive.
- Paginación.
- Búsqueda.
- Ordenamiento.
- Filtros.
- Estado activo/inactivo.
- Nivel de riesgo.
- Acciones por fila.
- Vista de detalle.

### Crear y editar

Usa exactamente `CreateClientDto` y `UpdateClientDto`.

Incluye validación con Zod para:

- Documento.
- Nombre completo.
- Correo.
- Teléfono.
- Dirección.
- Ingresos.
- Límite de crédito.
- Nivel de riesgo.

Maneja errores de negocio, prevención de doble envío, confirmación y mensajes de éxito.

### Detalle

Muestra información personal, contacto, ingresos, límite, riesgo, estado, préstamos, pagos y cobranzas relacionadas cuando la API los permita.

### Eliminación

Solicita confirmación, respeta permisos y utiliza únicamente el endpoint real. No simules eliminaciones localmente.

## 10. Productos crediticios

Implementa, si existen en la API:

- Listado.
- Búsqueda.
- Paginación.
- Crear.
- Editar.
- Activar/desactivar.
- Eliminar.
- Tasas.
- Plazos.
- Comisiones.
- Cargos por mora.
- Reglas de validación.

## 11. Préstamos

Implementa todos los endpoints reales de préstamos:

- Listado paginado.
- Búsqueda.
- Filtros por estado, cliente, producto y fechas.
- Crear préstamo.
- Actualizar cuando la API lo permita.
- Ver detalle.
- Ver cronograma.
- Ver cuotas.
- Ver saldo restante.
- Ver capital, intereses y mora.
- Ver estado y cobrador asignado.

El formulario debe validar cliente, producto, monto, plazo, fechas y valores negativos. Muestra una vista previa del cronograma cuando sea posible.

## 12. Cuotas

Implementa:

- Listado.
- Detalle.
- Estado.
- Fecha de vencimiento.
- Capital.
- Interés.
- Mora.
- Monto pagado.
- Saldo.
- Filtros por préstamo, estado y fecha.

Usa los enums reales del backend para estados como pendiente, parcial, pagada y vencida.

## 13. Pagos

Implementa los endpoints existentes para:

- Registrar pagos.
- Consultar pagos.
- Listar pagos.
- Filtrar pagos.
- Consultar pagos por préstamo o cliente.
- Revertir pagos cuando exista endpoint.
- Mostrar comprobantes cuando la API lo permita.

Soporta los campos reales del backend, incluyendo método de pago, monto, fecha, referencia, recibo, distribución, observaciones e idempotency key si existe.

Evita pagos duplicados y muestra claramente el resultado de cada operación.

## 14. Cobranzas

Implementa:

- Registrar gestión.
- Consultar gestiones por préstamo.
- Consultar promesas vencidas.
- Filtrar por resultado, canal y fecha.
- Registrar promesa de pago.
- Mostrar monto, fecha, notas y usuario responsable.

Respeta las validaciones del backend. Por ejemplo, una promesa debe tener fecha futura y monto mayor que cero cuando así lo defina la API.

## 15. Reportes, notificaciones y configuración

Usa exclusivamente endpoints reales.

Implementa reportes de cartera, mora, pagos, clientes, préstamos y cobranzas si están disponibles.

Implementa notificaciones con listado, filtros, estado leído/no leído y contador cuando existan endpoints.

Implementa configuración de parámetros solo para administradores y únicamente sobre operaciones soportadas por la API.

Si un módulo no existe en el backend, no generes datos falsos. Deja una pantalla informativa y documenta el endpoint faltante.

## 16. TanStack Query

Configura:

- Query client global.
- Caché.
- Reintentos controlados.
- Invalidación después de mutaciones.
- Paginación.
- Prefetch.
- Cancelación.
- Refetch manual.
- Estados de carga, error, éxito y vacío.

Después de cada mutación, invalida o actualiza las consultas relacionadas sin recargar innecesariamente toda la aplicación.

## 17. UX y errores

Todas las pantallas deben incluir:

- Skeleton loading.
- Estado vacío.
- Estado de error.
- Botón de reintento.
- Confirmaciones destructivas.
- Toasts.
- Validaciones por campo.
- Prevención de doble clic.
- Errores de red.
- Manejo de `401`, `403`, `404`, `409`, `422` y `500`.
- Fechas, monedas y porcentajes correctamente formateados.
- Accesibilidad básica.
- Navegación con teclado.

## 18. Pruebas

Crea pruebas con Vitest, React Testing Library y MSW para:

- Login y logout.
- Protección de rutas.
- Refresh token.
- Interceptores de Axios.
- Normalización de errores.
- Validaciones.
- Listados y paginación.
- Creación y edición de clientes.
- Creación de préstamos.
- Registro de pagos.
- Registro de cobranzas.
- Permisos por rol.
- Estados de carga, vacío y error.

## 19. Seguridad

Debes:

- No exponer secretos.
- No incluir cadenas de conexión.
- No acceder a SQL Server desde el navegador.
- No confiar exclusivamente en permisos del frontend.
- No almacenar contraseñas.
- No imprimir tokens.
- Usar HTTPS en producción.
- Usar cookies HttpOnly si el backend las soporta.
- Manejar correctamente la expiración de sesión.

## 20. Documentación

Crea un `README.md` con:

- Requisitos.
- Instalación.
- Variables de entorno.
- Comandos.
- Ejecución en desarrollo.
- Build de producción.
- Pruebas.
- Estructura del proyecto.
- Configuración de la API.
- Autenticación.
- Roles y permisos.
- Generación de tipos desde Swagger.
- Solución de problemas.

Incluye un `.env.example` sin secretos.

## 21. Validación final obligatoria

Ejecuta y corrige todos los errores de:

```bash
npm install
npm run lint
npm run typecheck
npm run test
npm run build
```

También debes:

1. Ejecutar el backend.
2. Verificar Swagger/OpenAPI.
3. Probar login.
4. Probar al menos un endpoint por módulo.
5. Verificar respuestas `401` y `403`.
6. Verificar formularios inválidos.
7. Verificar errores de red.
8. Verificar paginación.
9. Verificar diseño responsive.
10. Confirmar que no existan errores de consola.
11. Confirmar que el navegador nunca se conecte directamente a SQL Server.
12. Confirmar que todos los endpoints consumidos existan realmente.
13. Confirmar que el backend compile correctamente.
14. Confirmar que las migraciones estén actualizadas y aplicables.

Si un endpoint no existe o su contrato difiere, no inventes una solución silenciosa. Documenta el endpoint, el error y la modificación necesaria.

## Resultado esperado

Al finalizar debe existir una aplicación React lista para producción que:

- Consuma la API real de CreditFlow.
- Respete sus DTOs y contratos.
- Utilice autenticación JWT.
- Respete roles y políticas.
- Gestione clientes, créditos, préstamos, cuotas, pagos y cobranzas.
- Tenga estados de carga, error y vacío.
- Sea responsive.
- Incluya pruebas.
- Compile correctamente.
- No se conecte directamente a SQL Server.
- No contenga funcionalidades falsas ni endpoints inventados.

Comienza inspeccionando los controladores, DTOs y Swagger del backend. Después genera el inventario de endpoints y la matriz de permisos antes de crear los componentes React.
