# Requisitos del backend para el frontend de CreditFlow

Para que el frontend React funcione correctamente sobre el backend .NET 10, el backend debe ofrecer, además de los endpoints de negocio, contratos, seguridad y respuestas consistentes.

> El frontend debe comunicarse exclusivamente con la API HTTP. Nunca debe conectarse directamente a SQL Server. Todas las operaciones sobre la base de datos deben realizarse mediante la API.

## 1. Contrato OpenAPI completo

Swagger/OpenAPI debe documentar:

- Todos los endpoints.
- Métodos HTTP y rutas.
- Parámetros de ruta y query string.
- DTOs de entrada y salida.
- Códigos HTTP posibles.
- Requisitos de autenticación.
- Roles y políticas.
- Ejemplos de solicitudes y respuestas.
- Paginación, filtros, búsqueda y ordenamiento.
- Códigos de error de negocio.

Idealmente, el frontend debe generar sus tipos TypeScript desde Swagger:

```bash
npx openapi-typescript http://localhost:5000/swagger/v1/swagger.json \
  -o src/types/api.generated.ts
```

## 2. Respuestas consistentes

Todas las respuestas deberían seguir una estructura uniforme.

### Respuesta exitosa

```json
{
  "data": {},
  "message": "Operación realizada correctamente",
  "traceId": "..."
}
```

### Respuesta paginada

```json
{
  "items": [],
  "pageNumber": 1,
  "pageSize": 20,
  "totalCount": 150,
  "totalPages": 8
}
```

### Respuesta de error

```json
{
  "code": "CLIENT_002",
  "message": "No se encontró el cliente",
  "details": {},
  "traceId": "..."
}
```

Esta uniformidad permite que Axios, TanStack Query y los formularios React manejen los resultados de forma predecible.

## 3. Autenticación completa

El backend debería definir claramente endpoints equivalentes a:

```text
POST /api/auth/login
POST /api/auth/refresh
POST /api/auth/logout
GET  /api/auth/me
```

También debe definir:

- Duración del access token.
- Duración del refresh token.
- Revocación de tokens.
- Expiración de sesiones.
- Sesiones múltiples.
- Respuesta clara para `401 Unauthorized`.
- Claims de usuario, rol y permisos.

Recomendación:

- Access token de corta duración.
- Refresh token en cookie `HttpOnly`, `Secure` y `SameSite` adecuado.
- Protección CSRF cuando se utilicen cookies.

## 4. CORS

El backend debe permitir únicamente los orígenes necesarios:

```csharp
builder.Services.AddCors(options =>
{
	options.AddPolicy("Frontend", policy =>
	{
		policy
			.WithOrigins("http://localhost:5173")
			.AllowAnyHeader()
			.AllowAnyMethod()
			.AllowCredentials();
	});
});
```

En producción debe configurarse el dominio real del frontend. No se recomienda usar `AllowAnyOrigin()`.

## 5. Paginación estándar

Todos los listados grandes deberían aceptar parámetros consistentes:

```text
pageNumber
pageSize
search
sortBy
sortDescending
```

La respuesta debería mantener el mismo formato en clientes, préstamos, cuotas, pagos y cobranzas:

```json
{
  "items": [],
  "pageNumber": 1,
  "pageSize": 20,
  "totalCount": 150,
  "totalPages": 8
}
```

## 6. Validación por campo

Para que React Hook Form pueda mostrar errores correctamente, el backend debería devolver errores asociados a las propiedades:

```json
{
  "code": "VALIDATION_ERROR",
  "message": "La solicitud contiene errores",
  "errors": {
	"email": [
	  "El correo no tiene un formato válido"
	],
	"creditLimit": [
	  "El límite debe ser mayor que cero"
	]
  }
}
```

## 7. Códigos HTTP

Mantén una convención uniforme:

- `200 OK`: consulta o actualización exitosa.
- `201 Created`: creación exitosa.
- `204 NoContent`: eliminación o acción sin contenido.
- `400 BadRequest`: datos inválidos.
- `401 Unauthorized`: sesión inválida o expirada.
- `403 Forbidden`: permisos insuficientes.
- `404 NotFound`: recurso inexistente.
- `409 Conflict`: duplicados o conflicto de estado.
- `422 UnprocessableEntity`: validación de negocio.
- `500 InternalServerError`: error inesperado.

El frontend utilizará estas diferencias para mostrar mensajes adecuados.

## 8. Endpoints recomendables

Verifica si existen endpoints para las siguientes capacidades.

### Usuario actual

```text
GET /api/auth/me
```

### Catálogos

```text
GET /api/catalogs/loan-statuses
GET /api/catalogs/payment-methods
GET /api/catalogs/collection-outcomes
GET /api/catalogs/risk-levels
```

### Dashboard

```text
GET /api/dashboard/summary
GET /api/dashboard/portfolio
GET /api/dashboard/payments
GET /api/dashboard/overdue
```

### Auditoría

```text
GET /api/audit
GET /api/audit/{id}
```

### Notificaciones

```text
GET   /api/notifications
PATCH /api/notifications/{id}/read
GET   /api/notifications/unread-count
```

### Exportaciones

```text
GET /api/reports/clients/export
GET /api/reports/loans/export
GET /api/reports/payments/export
```

Estos endpoints solo deben agregarse si el negocio realmente los necesita y si se documentan en Swagger.

## 9. Acciones de negocio explícitas

Para operaciones sensibles, es preferible utilizar acciones específicas en vez de permitir modificar estados arbitrarios con un `PUT` genérico:

```text
POST /api/loans/{id}/approve
POST /api/loans/{id}/reject
POST /api/loans/{id}/disburse
POST /api/loans/{id}/cancel
POST /api/payments/{id}/reverse
POST /api/clients/{id}/activate
POST /api/clients/{id}/deactivate
```

Esto ayuda a evitar estados inválidos y centraliza las reglas de negocio en el backend.

## 10. Idempotencia

Las operaciones financieras deberían aceptar una clave de idempotencia:

```http
Idempotency-Key: 8f4e3f56-...
```

Especialmente para:

- Registro de pagos.
- Desembolsos.
- Reversiones.
- Creación de préstamos.
- Procesos de cobranza.

Esto evita duplicados cuando el usuario hace doble clic o la red reintenta una solicitud.

## 11. Transacciones y concurrencia

El backend debe proteger las operaciones financieras mediante:

- Transacciones.
- Control de concurrencia.
- `RowVersion` o equivalente.
- Validación de saldo antes de registrar pagos.
- Prevención de pagos simultáneos.
- Prevención de sobregiros.
- Validación de préstamos pagados o cancelados.

El frontend puede mostrar conflictos, pero la protección debe estar implementada en el backend.

## 12. Fechas y monedas

Define una única convención:

- Fechas en UTC.
- Formato ISO 8601.
- Moneda como número decimal, nunca como texto formateado.
- Zona horaria documentada.
- Precisión monetaria definida.

Ejemplo:

```json
{
  "amount": 1250.50,
  "createdAt": "2026-01-15T18:30:00Z"
}
```

## 13. Filtros y búsquedas

Los endpoints deberían aceptar filtros de forma consistente:

```text
search
status
clientId
loanProductId
fromDate
toDate
pageNumber
pageSize
```

La respuesta debe mantener el mismo contrato en clientes, préstamos, cuotas, pagos y cobranzas.

## 14. Archivos

Si el sistema necesita documentos de identidad, comprobantes, contratos o reportes, el backend debe definir:

- Endpoint de carga.
- Uso de `multipart/form-data`.
- Tamaño máximo.
- Extensiones permitidas.
- Validación del contenido.
- Nombre y tipo de archivo.
- Endpoint de descarga.
- Control de permisos.
- Eliminación o retención de archivos.

## 15. Notificaciones en tiempo real

Para alertas de pagos, vencimientos o cobranzas se puede utilizar:

- SignalR.
- Server-Sent Events.
- Polling controlado.

Por ejemplo:

```text
GET /api/notifications/unread-count
```

También puede utilizarse un hub de SignalR si se requieren notificaciones en tiempo real.

## 16. Health checks

Expón endpoints como:

```text
GET /health
GET /health/ready
GET /health/live
```

Deben verificar, según corresponda:

- Estado de la aplicación.
- Conexión con SQL Server.
- Servicios externos.
- Disponibilidad de dependencias.
- Estado de migraciones, si se decide incluirlo.

## 17. Observabilidad

Cada respuesta debería incluir un `traceId`. El backend también debería registrar:

- Usuario.
- Endpoint.
- Tiempo de respuesta.
- Código HTTP.
- Excepciones.
- Operación de negocio.
- Correlation ID.

El frontend debe conservar el `traceId` para soporte técnico.

## 18. Migraciones y base de datos

Antes de conectar el frontend al entorno real, el backend debe cumplir:

- Compilación exitosa.
- Migraciones reconocidas por EF Core.
- Snapshot actualizado.
- Migraciones aplicables.
- Base de datos creada correctamente.
- Seed ejecutado de forma segura.
- No ejecutar migraciones destructivas automáticamente en producción.

En CreditFlow es especialmente importante revisar esto porque `Update-Database` detectó cambios pendientes y EF Core reconoció solo parte de las migraciones existentes.

## 19. Seguridad adicional

El backend debería incluir:

- Rate limiting.
- Política de contraseñas.
- Bloqueo por intentos fallidos.
- Límites de tamaño de request.
- Protección contra SQL Injection mediante EF Core.
- Protección contra XSS.
- Headers de seguridad.
- HTTPS obligatorio.
- Auditoría de acciones críticas.
- Permisos por recurso, no solo por rol.

## 20. Prioridad de implementación

Se recomienda este orden:

1. Corregir migraciones y snapshot de EF Core.
2. Confirmar que `Update-Database` funciona.
3. Completar Swagger/OpenAPI.
4. Estandarizar respuestas y errores.
5. Completar autenticación y refresh token.
6. Configurar CORS.
7. Definir paginación.
8. Definir roles y permisos.
9. Definir endpoints de dashboard.
10. Generar tipos TypeScript desde Swagger.
11. Construir el frontend módulo por módulo.
12. Ejecutar pruebas de integración frontend-backend.

## Regla principal

El frontend debe consumir la API y nunca la base de datos directamente. El backend debe ser responsable de la seguridad, validación, reglas de negocio, transacciones y persistencia.
