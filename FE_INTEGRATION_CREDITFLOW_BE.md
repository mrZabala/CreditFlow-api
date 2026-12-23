# Integración FE ↔ CreditFlow BE (.NET 10)

Documento de integración para trabajar con la versión actual del backend CreditFlow.

## 1. Datos generales

- **Base URL:** la URL configurada para el proyecto `CreditFlow` en cada ambiente.
- **API base:** `/api`
- **Swagger:** `/swagger`
- **Formato:** JSON salvo endpoints de archivos.
- **Serialización JSON:** `camelCase`.
- **Fechas:** ISO 8601, preferiblemente UTC. Ejemplo: `2026-01-30T15:00:00Z`.
- **Enums:** se serializan como enteros, no como strings.
- **Paginación predeterminada:** `pageNumber=1`, `pageSize=20`.
- **Máximo de página:** 100.
- **Aislamiento multi-tenant:** el FE no debe enviar `tenantId` en las solicitudes; el backend lo obtiene del JWT y del contexto autenticado.

Todas las solicitudes autenticadas deben incluir:

```http
Authorization: Bearer <accessToken>
Content-Type: application/json
```

Para archivos se usa `multipart/form-data`; no establecer manualmente el header `Content-Type` porque el navegador debe agregar el boundary.

---

## 2. Autenticación

### `POST /api/auth/login`

No requiere autenticación.

Request:

```json
{
  "usernameOrEmail": "admin@empresa.com",
  "password": "Password123!"
}
```

Response:

```json
{
  "token": "<jwt>",
  "refreshToken": "<refresh-token>",
  "user": {
	"id": 1,
	"tenantId": 10,
	"fullName": "Administrador",
	"username": "admin",
	"email": "admin@empresa.com",
	"role": "TenantAdmin",
	"lastLoginDate": "2026-01-30T15:00:00Z"
  }
}
```

Guardar el access token y refresh token de forma segura. El JWT contiene el usuario, rol y tenant activo.

### `POST /api/auth/refresh`

No requiere autenticación.

```json
{
  "refreshToken": "<refresh-token>"
}
```

### `POST /api/auth/revoke`

Requiere autenticación. Revoca el refresh token actual.

```json
{
  "refreshToken": "<refresh-token>"
}
```

Response: `204 No Content`.

### `GET /api/auth/me`

Requiere autenticación. Devuelve el usuario actual.

### `GET /api/auth/roles`

Público. Devuelve los roles disponibles.

### `POST /api/auth/register`

Requiere rol administrador (`TenantAdmin` o `SuperAdmin`). El frontend administrativo debe preferir `/api/users` para la gestión completa de usuarios.

```json
{
  "fullName": "Gestor Uno",
  "username": "gestor1",
  "email": "gestor1@empresa.com",
  "password": "Password123!",
  "roleId": 4
}
```

### Roles actuales

| Rol | Uso |
|---|---|
| `SuperAdmin` | Administración global de tenants |
| `TenantAdmin` | Administrador de la empresa; equivale al `Admin` solicitado por el frontend |
| `Analyst` | Consulta y operación crediticia/reportes |
| `Collector` | Trabajo sobre cuentas de cartera asignadas |

El backend define `Admin` como alias de `TenantAdmin`. El FE debe comparar el valor recibido en el JWT/usuario con `TenantAdmin`.

---

## 3. Respuestas de error

El filtro global devuelve un objeto similar a:

```json
{
  "code": "AUTH_FORBIDDEN",
  "message": "No tienes permisos suficientes para realizar esta acción.",
  "statusCode": 403
}
```

Códigos relevantes:

| Código | Significado |
|---|---|
| `AUTH_FORBIDDEN` | El usuario no tiene autorización o intenta acceder a una cuenta ajena |
| `AUTH_003` | Email o username duplicado |
| `AUTH_004` | Rol inexistente |
| `USER_001` | El administrador intentó archivarse a sí mismo |
| `USER_404` | Usuario no encontrado |
| `TENANT_CONTEXT_REQUIRED` | Falta tenant en el contexto autenticado |
| `PORT_001` | Lista de gestores vacía o contiene gestores inválidos |
| `PORT_002` | Moneda no soportada |
| `PORT_404` | Cartera o cuenta no encontrada |
| `PORT_FILE_001` | Archivo vacío o mayor de 20 MB |
| `COLL_001` | Fecha de promesa no futura |
| `COLL_002` | Monto prometido no positivo |
| `TEAM_404` | Equipo no encontrado |

El FE debe tratar `401` como sesión expirada y `403` como falta de permisos o aislamiento de datos.

---

## 4. Paginación

Request:

```http
GET /api/clients/paged?pageNumber=1&pageSize=20&search=juan&sortBy=fullName&sortDescending=false
```

Response genérica:

```json
{
  "items": [],
  "pageNumber": 1,
  "pageSize": 20,
  "totalCount": 0,
  "totalPages": 0,
  "hasPreviousPage": false,
  "hasNextPage": false
}
```

`search` y `sortBy` son opcionales. No deben enviarse como `null` si el cliente HTTP genera problemas; también pueden omitirse.

---

## 5. Gestión de usuarios

Todos los endpoints requieren `CanManageUsers`, normalmente `TenantAdmin` o `SuperAdmin`.

### `GET /api/users`

Lista básica de usuarios existentes.

### `GET /api/users/paged`

```http
GET /api/users/paged?pageNumber=1&pageSize=20&search=ana&role=Collector&includeArchived=false
```

Response `PagedResponseDto<ManagedUserDto>`:

```json
{
  "items": [
	{
	  "id": 5,
	  "fullName": "Ana Gestora",
	  "username": "ana",
	  "email": "ana@empresa.com",
	  "roleId": 4,
	  "role": "Collector",
	  "active": true,
	  "isArchived": false,
	  "assignedAccountsCount": 12,
	  "attendedAccountsCount": 0,
	  "targetClientsCount": 50,
	  "collectionGoalAmount": 100000.00,
	  "collectedAmount": 0.00,
	  "goalDueDate": null,
	  "teamId": 2,
	  "teamName": "Cobranza Norte",
	  "lastLoginDate": null,
	  "creationDate": "2026-01-30T15:00:00Z"
	}
  ],
  "pageNumber": 1,
  "pageSize": 20,
  "totalCount": 1,
  "totalPages": 1,
  "hasPreviousPage": false,
  "hasNextPage": false
}
```

### `GET /api/users/collectors`

Devuelve gestores activos y no archivados:

```json
[
  {
	"id": 5,
	"fullName": "Ana Gestora",
	"username": "ana",
	"email": "ana@empresa.com",
	"activeAssignedAccounts": 12,
	"activeAssignedBalance": 85000.50
  }
]
```

### `GET /api/users/{id}`

Obtiene el detalle de un usuario.

### `POST /api/users`

```json
{
  "fullName": "Ana Gestora",
  "username": "ana",
  "email": "ana@empresa.com",
  "password": "Password123!",
  "roleId": 4
}
```

### `PUT /api/users/{id}`

```json
{
  "fullName": "Ana Gestora Actualizada",
  "email": "ana.actualizada@empresa.com",
  "roleId": 4,
  "active": true,
  "newPassword": "NuevaPassword123!"
}
```

`newPassword` es opcional; enviarlo vacío significa no cambiar la contraseña.

### `PATCH /api/users/{id}/archive`

Archiva el usuario, marca `active=false`, conserva el historial y revoca sus refresh tokens.

Response: `204 No Content`.

### `PATCH /api/users/{id}/restore`

Restaura el usuario y devuelve `ManagedUserDto`.

### `PUT /api/users/{id}/goal`

```json
{
  "collectionGoalAmount": 100000.00,
  "targetClientsCount": 50,
  "goalDueDate": "2026-02-28T23:59:59Z",
  "teamId": 2
}
```

---

## 6. Equipos y metas

### `GET /api/teams`

Roles: `TenantAdmin`, `Analyst`, `SuperAdmin`.

```json
[
  {
	"id": 2,
	"name": "Cobranza Norte",
	"description": "Equipo zona norte",
	"supervisorUserId": 3,
	"currency": "DOP",
	"teamGoalAmount": 500000.00,
	"goalDueDate": "2026-02-28T23:59:59Z",
	"active": true,
	"members": []
  }
]
```

### `GET /api/teams/performance`

Devuelve KPIs globales, equipos y gestores.

### `POST /api/teams`

Roles: `TenantAdmin`, `SuperAdmin`.

```json
{
  "name": "Cobranza Norte",
  "description": "Equipo zona norte",
  "supervisorUserId": 3,
  "currency": "DOP",
  "teamGoalAmount": 500000.00,
  "goalDueDate": "2026-02-28T23:59:59Z"
}
```

### `PUT /api/teams/{id}`

Mismo contrato anterior, agregando:

```json
{
  "active": true
}
```

### `PATCH /api/teams/{id}/archive`

Response: `204 No Content`.

---

## 7. Carteras: enums

### `PortfolioCollectionType`

| Valor | Nombre |
|---:|---|
| 1 | `CompulsiveCollection` |
| 2 | `CreditCardSales` |
| 3 | `CreditCardRecovery` |
| 4 | `PersonalLoans` |
| 5 | `PreventiveCollection` |
| 6 | `WrittenOffPortfolio` |

### `PortfolioBatchStatus`

| Valor | Nombre |
|---:|---|
| 1 | `PendingAssignment` |
| 2 | `Assigned` |
| 3 | `InProgress` |
| 4 | `Completed` |
| 5 | `Archived` |

### `PortfolioAccountStatus`

| Valor | Nombre |
|---:|---|
| 1 | `Pending` |
| 2 | `Contacted` |
| 3 | `PromiseToPay` |
| 4 | `PaymentAgreement` |
| 5 | `Paid` |
| 6 | `Unreachable` |
| 7 | `LegalEscalation` |

### `SplitStrategy`

| Valor | Nombre |
|---:|---|
| 1 | `EqualCount` |
| 2 | `BalancedByAmount` |

---

## 8. Importación de carteras

Solo `TenantAdmin`/`SuperAdmin` puede importar y asignar carteras.

Formatos esperados: `.csv`, `.txt`, `.xlsx`, `.xls`, `.pdf`.

Tamaño máximo: **20 MB**.

### `POST /api/portfolios/preview`

`multipart/form-data`:

| Campo | Tipo | Obligatorio |
|---|---|---|
| `file` | archivo | Sí |

Response:

```json
{
  "fileName": "cartera.csv",
  "fileType": "csv",
  "totalRowsDetected": 100,
  "validRows": 98,
  "duplicateRows": 0,
  "invalidRows": 2,
  "totalDebtAmount": 1250000.00,
  "detectedColumns": ["documento", "nombre", "cuenta", "deuda"],
  "suggestedMapping": {
	"documentNumber": "documento",
	"debtorName": "nombre",
	"externalAccountNumber": "cuenta",
	"totalDebt": "deuda"
  },
  "sampleRows": [],
  "warnings": []
}
```

El FE debe mostrar `warnings`, `invalidRows` y `validationError` antes de confirmar la importación.

### Columnas reconocidas

- Documento: `documento`, `cedula`, `rnc`, `documentnumber`, `id_cliente`, `identificacion`
- Deudor: `nombre`, `cliente`, `deudor`, `fullname`, `debtorname`, `titular`
- Cuenta: `cuenta`, `tarjeta`, `prestamo`, `contrato`, `account`, `externalaccountnumber`, `numero_cuenta`
- Teléfono: `telefono`, `celular`, `phone`, `tel`, `movil`
- Deuda: `deuda`, `saldo`, `monto`, `balance`, `totaldebt`, `adeudado`
- Días de atraso: `dias_atraso`, `mora_dias`, `dpd`, `dayspastdue`, `atraso`
- Producto: `producto`, `tipo_tarjeta`, `productname`

La validación requiere al menos documento o cuenta, nombre del deudor y deuda mayor o igual a cero.

### `POST /api/portfolios/import`

`multipart/form-data`:

| Campo | Tipo | Obligatorio |
|---|---|---|
| `file` | archivo | Sí |
| `name` | string | Sí |
| `sourceEntity` | string | Sí |
| `currency` | string | Sí: `DOP`, `USD`, `EUR` |
| `collectionType` | integer | Sí |
| `columnMappingJson` | string JSON | No |

Ejemplo conceptual:

```text
file=cartera.xlsx
name=Cartera Banco X Enero
sourceEntity=Banco X
currency=DOP
collectionType=3
columnMappingJson={"documentNumber":"cedula","debtorName":"cliente","totalDebt":"saldo"}
```

Response: `PortfolioBatchDto`.

### `GET /api/portfolios/mapping-templates`

Lista plantillas de mapeo disponibles.

### `DELETE /api/portfolios/mapping-templates/{id}`

Elimina lógicamente una plantilla. Response: `204 No Content`.

> La versión actual expone consulta y eliminación de plantillas. El formulario FE debe conservar `columnMappingJson` localmente si necesita reutilizar una plantilla mientras no exista endpoint de creación de plantilla independiente.

---

## 9. Consulta y asignación de carteras

### `GET /api/portfolios/paged`

Roles: `TenantAdmin`, `Analyst`, `SuperAdmin`.

```http
GET /api/portfolios/paged?pageNumber=1&pageSize=20&search=banco
```

### `GET /api/portfolios/{id}`

Devuelve el lote y sus contadores.

### `GET /api/portfolios/{id}/accounts`

```http
GET /api/portfolios/10/accounts?pageNumber=1&pageSize=20&search=juan
```

### `POST /api/portfolios/{id}/assign`

Roles: `TenantAdmin`, `SuperAdmin`.

```json
{
  "collectorIds": [5, 6, 7],
  "strategy": 1,
  "onlyUnassigned": true
}
```

- `strategy=1`: reparte por cantidad, round-robin.
- `strategy=2`: ordena por deuda descendente y asigna al gestor con menor acumulado.
- `onlyUnassigned=true`: solo cuentas sin gestor.
- Todos los gestores deben estar activos, no archivados y tener rol `Collector`.

Response:

```json
{
  "batchId": 10,
  "assignedTotal": 103,
  "distribution": [
	{
	  "collectorId": 5,
	  "collectorName": "Ana",
	  "collectorUsername": "ana",
	  "assignedAccounts": 35,
	  "contactedAccounts": 0,
	  "paidAccounts": 0,
	  "assignedDebt": 250000.00,
	  "recoveredAmount": 0.00
	}
  ]
}
```

---

## 10. Vista del gestor

### `GET /api/portfolios/my-summary`

Roles: `TenantAdmin`, `Collector`, `SuperAdmin`.

Devuelve:

```json
{
  "totalAssigned": 35,
  "pendingCount": 20,
  "contactedCount": 8,
  "promiseToPayCount": 4,
  "paidCount": 3,
  "totalAssignedDebt": 250000.00,
  "recoveredAmount": 0.00,
  "actionsToday": 6,
  "attendedClientsCount": 15,
  "targetClientsCount": 50,
  "collectionGoalAmount": 100000.00,
  "goalCompletionPercentage": 0.0,
  "goalDueDate": "2026-02-28T23:59:59Z",
  "daysRemaining": 29,
  "currency": "DOP",
  "teamName": "Cobranza Norte",
  "supervisorName": null
}
```

### `GET /api/portfolios/my-assignments`

```http
GET /api/portfolios/my-assignments?pageNumber=1&pageSize=20&search=juan
```

El backend filtra las cuentas por el usuario autenticado. El FE no debe intentar enviar un `collectorId` para consultar la cartera de otro gestor.

---

## 11. Acciones de cobranza

### `GET /api/portfolios/accounts/{accountId}/actions`

- Requiere autenticación.
- Un `Collector` solo puede consultar acciones de sus cuentas asignadas.
- Una cuenta ajena responde `403 AUTH_FORBIDDEN`.

### `POST /api/portfolios/accounts/{accountId}/actions`

Roles: `TenantAdmin`, `Collector`, `SuperAdmin`.

```json
{
  "channel": 1,
  "outcome": 1,
  "newStatus": 3,
  "notes": "Cliente promete pagar el viernes.",
  "promiseDate": "2026-02-06T15:00:00Z",
  "promisedAmount": 2500.00
}
```

`CollectionChannel`:

| Valor | Nombre |
|---:|---|
| 1 | `Call` |
| 2 | `WhatsApp` |
| 3 | `Email` |
| 4 | `Visit` |
| 5 | `SMS` |

`CollectionOutcome`:

| Valor | Nombre |
|---:|---|
| 1 | `PromiseToPay` |
| 2 | `NoContact` |
| 3 | `RefusalToPay` |
| 4 | `Restructuring` |

Reglas para `outcome=1`:

- `promiseDate` debe ser futura; si no, `COLL_001`.
- `promisedAmount` debe ser mayor que cero; si no, `COLL_002`.

Registrar una acción actualiza el estado de la cuenta y la fecha de última acción. Un lote `Assigned` pasa a `InProgress`; si todas sus cuentas quedan `Paid`, pasa a `Completed`.

---

## 12. Módulos crediticios existentes

### Clientes — `/api/clients`

- `GET /api/clients`
- `GET /api/clients/paged?pageNumber=1&pageSize=20&search=&sortBy=&sortDescending=false`
- `GET /api/clients/{id}`
- `GET /api/clients/by-document/{documentNumber}`
- `POST /api/clients` — requiere `CanManageCredits`
- `PUT /api/clients/{id}` — requiere `CanManageCredits`
- `DELETE /api/clients/{id}` — requiere `AdminOnly`

Request de cliente:

```json
{
  "documentNumber": "00100000000",
  "fullName": "Juan Pérez",
  "phone": "8095550000",
  "email": "juan@example.com",
  "address": "Santo Domingo",
  "monthlyIncome": 50000.00,
  "creditLimit": 200000.00,
  "riskLevel": 1
}
```

### Productos — `/api/loan-products`

- `GET /api/loan-products?onlyActive=true`
- `GET /api/loan-products/{id}`
- `POST /api/loan-products` — `AdminOnly`
- `PUT /api/loan-products/{id}` — `AdminOnly`
- `DELETE /api/loan-products/{id}` — `AdminOnly`

### Préstamos — `/api/loans`

- `GET /api/loans`
- `GET /api/loans/{id}`
- `GET /api/loans/client/{clientId}`
- `GET /api/loans/paged?pageNumber=1&pageSize=20&status=&clientId=`
- `POST /api/loans` — `CanManageCredits`
- `POST /api/loans/simulate` — `CanManageCredits`

Crear préstamo:

```json
{
  "clientId": 1,
  "loanProductId": 2,
  "principalAmount": 100000.00,
  "termMonths": 12,
  "interestRate": 18.5,
  "startDate": "2026-01-30T00:00:00Z",
  "firstPaymentDate": "2026-02-28T00:00:00Z"
}
```

### Pagos — `/api/payments`

- `GET /api/payments/{id}`
- `GET /api/payments/loan/{loanId}`
- `GET /api/payments/paged?pageNumber=1&pageSize=20&search=&sortBy=`
- `POST /api/payments` — `CanRegisterPayments`
- `POST /api/payments/{id}/reverse?reason=...` — `AdminOnly`

Crear pago:

```json
{
  "loanId": 10,
  "amount": 5000.00,
  "totalPaid": 5000.00,
  "paymentDate": "2026-01-30T15:00:00Z",
  "paymentMethod": 1,
  "referenceNumber": "REC-1001",
  "notes": "Pago en efectivo",
  "idempotencyKey": "frontend-operation-uuid"
}
```

`PaymentMethod`: `1 Cash`, `2 Transfer`, `3 Card`, `4 Deposit`.

### Cobranza de préstamos — `/api/collections`

- `GET /api/collections/loan/{loanId}`
- `GET /api/collections/overdue-promises`
- `POST /api/collections` — `CanManageCollections`

Este módulo es para acciones relacionadas con préstamos existentes. Para cuentas de carteras importadas usar `/api/portfolios/accounts/{accountId}/actions`.

### Reportes — `/api/reports`

- `GET /api/reports/portfolio-summary` — `CanManageCredits`
- `GET /api/reports/aging` — `CanManageCredits`
- `GET /api/reports/collector-performance` — `CanViewReports`

---

## 13. Tenants

### `POST /api/tenants/onboard`

Público. Crea una empresa y su administrador inicial.

```json
{
  "companyName": "Financiera Demo",
  "taxId": "RNC123456789",
  "companyEmail": "contacto@demo.com",
  "phone": "8095550000",
  "address": "Santo Domingo",
  "subscriptionPlan": "Basic",
  "maxUsers": 10,
  "adminFullName": "Admin Demo",
  "adminUsername": "admin.demo",
  "adminEmail": "admin@demo.com",
  "adminPassword": "Password123!"
}
```

### `GET /api/tenants`

Solo `SuperAdmin`.

### `PATCH /api/tenants/{id}/status`

Solo `SuperAdmin`.

```json
{
  "isActive": true
}
```

---

## 14. Recomendaciones de implementación FE

1. Crear un cliente HTTP centralizado con interceptor Bearer.
2. Ante `401`, intentar una sola renovación con `/api/auth/refresh`; si falla, limpiar sesión y redirigir al login.
3. Ante `403`, mostrar permiso insuficiente y no reintentar automáticamente.
4. Mantener los enums como números en requests y convertirlos a etiquetas en la UI.
5. No enviar `tenantId`, `assignedCollectorId` ni filtros de otro tenant para forzar acceso; el backend valida el contexto.
6. Usar `FormData` para preview/importación.
7. Mostrar errores por fila del preview antes de importar.
8. En asignación, validar que exista al menos un collector seleccionado.
9. Para collectors, ocultar módulos globales de clientes, préstamos, productos y carteras completas; usar principalmente `my-summary`, `my-assignments` y acciones.
10. Tratar `204` como respuesta exitosa sin intentar parsear JSON.
11. Usar `totalPages`, `hasNextPage` y `hasPreviousPage` del response paginado.
12. Mostrar montos usando la moneda enviada por el backend (`DOP`, `USD` o `EUR`).

---

## 15. Limitaciones conocidas de esta versión del BE

- La API actual de plantillas expone listar y eliminar; no existe un endpoint independiente para crear/guardar una plantilla desde el FE.
- La ruta de reasignación individual definida en el requerimiento original aún no está expuesta en el controlador actual.
- Los filtros avanzados de estado, tipo de cartera, origen, collector y `unassignedOnly` no están disponibles en todas las rutas actuales; el FE debe usar los parámetros realmente documentados arriba.
- `RecoveredAmount` y algunas métricas de metas todavía pueden llegar en cero porque dependen de integración adicional con pagos/recuperación.
- Antes de probar contra una base nueva debe existir una migración EF verificable para las tablas de carteras, equipos, metas y `User.TeamId`.
- El FE debe consultar Swagger como fuente final si el backend se actualiza, especialmente para cambios de contratos o nuevas migraciones.

---

## 16. Flujo recomendado de prueba

1. Crear un tenant con `/api/tenants/onboard`.
2. Iniciar sesión con el administrador.
3. Consultar `/api/auth/roles` y `/api/users/collectors`.
4. Crear dos usuarios con rol `Collector`.
5. Crear un equipo y asignar metas.
6. Subir un CSV/XLSX/TXT mediante `/api/portfolios/preview`.
7. Corregir el mapeo si existen advertencias o filas inválidas.
8. Importar mediante `/api/portfolios/import`.
9. Asignar la cartera con `strategy=1` y después probar `strategy=2`.
10. Iniciar sesión como cada collector.
11. Confirmar que `/api/portfolios/my-assignments` solo devuelve sus cuentas.
12. Registrar una acción de cobranza.
13. Intentar consultar una cuenta de otro collector y confirmar `403 AUTH_FORBIDDEN`.
14. Confirmar que el dashboard de equipos refleja la asignación.
