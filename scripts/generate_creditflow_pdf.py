from pathlib import Path
from html import escape
import textwrap

from reportlab.lib import colors
from reportlab.lib.enums import TA_CENTER, TA_LEFT
from reportlab.lib.pagesizes import A4
from reportlab.lib.styles import ParagraphStyle, getSampleStyleSheet
from reportlab.lib.units import mm
from reportlab.platypus import (
	BaseDocTemplate, PageTemplate, Frame, Paragraph, Spacer, PageBreak,
	Table, TableStyle, Preformatted, KeepTogether
)
from reportlab.pdfbase.ttfonts import TTFont
from reportlab.pdfbase import pdfmetrics

ROOT = Path(__file__).resolve().parents[1]
OUT = ROOT / "CreditFlow_Guia_Entrevista_Tecnica.pdf"


def read(rel):
	return (ROOT / rel).read_text(encoding="utf-8")


def lines(rel, start, end):
	data = read(rel).splitlines()
	return "\n".join(data[start - 1:end])


def code_text(value, width=96):
	# Manual wrapping prevents long LINQ/configuration lines from being clipped.
	result = []
	for line in value.splitlines():
		if len(line) <= width:
			result.append(line)
		else:
			result.extend(textwrap.wrap(line, width=width, replace_whitespace=False,
										drop_whitespace=False) or [""])
	return "\n".join(result)


styles = getSampleStyleSheet()
styles.add(ParagraphStyle(name="CoverTitle", parent=styles["Title"], fontName="Helvetica-Bold",
						  fontSize=25, leading=31, alignment=TA_CENTER, textColor=colors.HexColor("#0B1F3A"),
						  spaceAfter=12))
styles.add(ParagraphStyle(name="CoverSub", parent=styles["Normal"], fontName="Helvetica",
						  fontSize=12, leading=18, alignment=TA_CENTER, textColor=colors.HexColor("#40566F")))
styles.add(ParagraphStyle(name="H1x", parent=styles["Heading1"], fontName="Helvetica-Bold",
						  fontSize=17, leading=21, textColor=colors.HexColor("#0B1F3A"), spaceBefore=10, spaceAfter=8))
styles.add(ParagraphStyle(name="H2x", parent=styles["Heading2"], fontName="Helvetica-Bold",
						  fontSize=12.5, leading=16, textColor=colors.HexColor("#176B87"), spaceBefore=9, spaceAfter=5))
styles.add(ParagraphStyle(name="Bodyx", parent=styles["BodyText"], fontName="Helvetica",
						  fontSize=9.1, leading=12.6, alignment=TA_LEFT, spaceAfter=5))
styles.add(ParagraphStyle(name="Smallx", parent=styles["BodyText"], fontName="Helvetica",
						  fontSize=7.8, leading=10.2, textColor=colors.HexColor("#4B5563"), spaceAfter=4))
styles.add(ParagraphStyle(name="Bulletx", parent=styles["BodyText"], fontName="Helvetica",
						  fontSize=9, leading=12, leftIndent=13, firstLineIndent=-8, bulletIndent=3, spaceAfter=3))
styles.add(ParagraphStyle(name="Callout", parent=styles["BodyText"], fontName="Helvetica-Bold",
						  fontSize=9, leading=12.5, textColor=colors.HexColor("#0B1F3A"),
						  backColor=colors.HexColor("#EAF4F6"), borderColor=colors.HexColor("#7DB8C4"),
						  borderWidth=0.7, borderPadding=7, spaceBefore=5, spaceAfter=7))
styles.add(ParagraphStyle(name="CodeBlock", parent=styles["Code"], fontName="Courier",
						  fontSize=6.6, leading=8.2, textColor=colors.HexColor("#E7EDF3"),
						  backColor=colors.HexColor("#17212B"), borderColor=colors.HexColor("#2E4355"),
						  borderWidth=0.5, borderPadding=6, spaceBefore=4, spaceAfter=7))
styles.add(ParagraphStyle(name="TOC", parent=styles["BodyText"], fontName="Helvetica",
						  fontSize=10, leading=16, leftIndent=8, textColor=colors.HexColor("#1F2937")))


def P(text, style="Bodyx"):
	return Paragraph(text, styles[style])


def bullet(text):
	return Paragraph("• " + text, styles["Bulletx"])


def code(value, source=None):
	body = escape(code_text(value)).replace("\n", "<br/>")
	items = [Paragraph(body, styles["CodeBlock"])]
	if source:
		items.append(P(f"Fuente: <font name='Courier'>{escape(source)}</font>", "Smallx"))
	return items


def callout(text):
	return P(text, "Callout")


class InterviewDoc(BaseDocTemplate):
	def __init__(self, filename):
		super().__init__(filename, pagesize=A4, rightMargin=17*mm, leftMargin=17*mm,
						 topMargin=17*mm, bottomMargin=16*mm, title="CreditFlow — Guía Técnica de Arquitectura y Entrevista")
		frame = Frame(self.leftMargin, self.bottomMargin, self.width, self.height, id="normal")
		self.addPageTemplates([PageTemplate(id="main", frames=frame, onPage=self.decorate)])

	def decorate(self, canvas, doc):
		canvas.saveState()
		w, h = A4
		if doc.page > 1:
			canvas.setStrokeColor(colors.HexColor("#D6E2EA"))
			canvas.line(17*mm, h-12*mm, w-17*mm, h-12*mm)
			canvas.setFont("Helvetica", 7.5)
			canvas.setFillColor(colors.HexColor("#617385"))
			canvas.drawString(17*mm, h-9*mm, "CreditFlow | Guía técnica de entrevista")
			canvas.drawRightString(w-17*mm, 9*mm, f"Página {doc.page}")
		canvas.restoreState()


story = []

# Cover
story += [Spacer(1, 35*mm), P("CreditFlow — Guía Técnica de Arquitectura y Entrevista", "CoverTitle"),
		  P(".NET 10 · ASP.NET Core · EF Core · SQL Server · Multi-tenancy · BPO/CRM", "CoverSub"),
		  Spacer(1, 13*mm),
		  Table([[P("Documento de estudio basado exclusivamente en el código real del repositorio CreditFlow-api.", "Bodyx")]],
				colWidths=[150*mm], style=TableStyle([
					("BACKGROUND", (0,0), (-1,-1), colors.HexColor("#EAF4F6")),
					("BOX", (0,0), (-1,-1), 0.7, colors.HexColor("#7DB8C4")),
					("LEFTPADDING", (0,0), (-1,-1), 10), ("RIGHTPADDING", (0,0), (-1,-1), 10),
					("TOPPADDING", (0,0), (-1,-1), 10), ("BOTTOMPADDING", (0,0), (-1,-1), 10),
				])),
		  Spacer(1, 13*mm), P("Versión del checkout analizado: rama main · TargetFramework net10.0", "CoverSub"),
		  PageBreak()]

# Static TOC
story += [P("Índice", "H1x")]
toc = [
	"1. Cómo defender la arquitectura completa",
	"2. Fundamentos C# y EF Core presentes en el código",
	"3. Multi-tenancy, soft-delete y Expression Trees",
	"4. DI, pipeline HTTP, errores y seguridad",
	"5. Background workers y WFM/asistencia",
	"6. Vertical slice: Bank y ClientPhone",
	"7. Vertical slice: Client 360° y CardLead",
	"8. Vertical slice: PortfolioBatch / PortfolioAccount e importación upsert",
	"9. Vertical slice: PortfolioAccountPayment y conciliación",
	"10. Vertical slice: AttendanceLog y operación del agente",
	"11. Diferenciadores arquitectónicos y límites reales",
	"12. 15 preguntas trampa con respuesta corta y contundente",
	"Apéndice A. Código completo real de BaseRepository",
	"Apéndice B. Program.cs completo real",
]
for item in toc:
	story.append(P(item, "TOC"))
story += [Spacer(1, 6), callout("Regla de defensa: cuando el código usa DbContext directamente (por ejemplo, BpoCrmService y PortfolioService), dilo así. No atribuyas repositorios específicos a módulos donde no existen."), PageBreak()]

# 1 Architecture
story += [P("1. Cómo defender la arquitectura completa", "H1x"),
		  P("CreditFlow implementa una arquitectura en capas pragmática. No es Clean Architecture estricta ni Vertical Slice puro: la API referencia servicios y DataAccess; BussinesLogic referencia DataAccess; Domain contiene entidades; Common contiene contratos y utilidades.", "Bodyx"),
		  P("Mapa de proyectos", "H2x"),
		  bullet("CreditFlow: host ASP.NET Core, controllers, autenticación/autorización, Swagger, CORS, health checks y pipeline."),
		  bullet("CreditFlow.Service: DTOs, servicios de negocio, perfiles AutoMapper, DI, helpers JWT y workers."),
		  bullet("CreditFlow.DataAccess: DbContext, Fluent API, repositorios, migraciones, seeder y factory de diseño."),
		  bullet("CreditFLow.Domain: entidades y contratos de dominio como ITenantEntity."),
		  bullet("CreditFlow.Common: enums, excepciones, paginación, helpers y ICurrentUserService."),
		  P("Dependencia y flujo", "H2x"),
		  code("HTTP Request\n  -> Controller + [Authorize(Policy)]\n  -> Service / reglas / RequireTenant / RequireUser\n  -> AutoMapper o proyección LINQ\n  -> Repository o CreditFlowDbContext\n  -> Query filter TenantId + IsDeleted\n  -> EF Core SQL Server\n  -> DTO / HTTP response", "Arquitectura derivada de Program.cs, Controllers, Services y CreditFlowDbContext"),
		  P("La arquitectura tiene dos rutas de acceso a datos. Los módulos de préstamos/clientes/pagos usan repositorios como BaseRepository, LoanRepository y ClientRepository. Los módulos BPO/CRM, portfolios y asistencia operan directamente sobre CreditFlowDbContext dentro del servicio. Eso es una decisión real de este checkout y conviene explicarla como una evolución de la solución, no ocultarla.", "Bodyx"),
		  P("Decisiones arquitectónicas que sí están implementadas", "H2x"),
		  bullet("Repository y una Unit of Work implícita en DbContext; no hay clase UnitOfWork independiente."),
		  bullet("DTOs en la frontera HTTP para no devolver entidades directamente."),
		  bullet("Fluent API centralizada mediante IEntityTypeConfiguration<T>."),
		  bullet("Aislamiento tenant transversal mediante filtros globales y validación en SaveChanges."),
		  bullet("Transacciones explícitas en operaciones financieras y de cartera."),
		  bullet("Soft-delete y auditoría transversal mediante BaseEntity, PortfolioAuditLog y ApplyAuditFields."),
		  bullet("No se observan CQRS, MediatR, Strategy formal ni un dominio completamente independiente de infraestructura."),
		  PageBreak()]

# 2 Fundamentals
story += [P("2. Fundamentos C# y EF Core presentes en el código", "H1x"),
		  P("Colecciones y propiedades", "H2x"),
		  P("En entidades EF Core, ICollection<T> expresa una navegación de colección que EF puede materializar y que admite agregar/quitar elementos. Se inicializa con List<T>, que es la implementación concreta. En contratos de salida se usa IReadOnlyList<T> para comunicar que el consumidor recibe una colección de lectura.", "Bodyx"),
		  code(lines("CreditFLow.Domain/Entities/Client.cs", 5, 26), "CreditFLow.Domain/Entities/Client.cs:5-26"),
		  bullet("ICollection<T>: apropiada para navegaciones mutables de entidades (`Phones`, `CardLeads`)."),
		  bullet("List<T>: implementación concreta; no es necesario exponerla como tipo público si se quiere limitar la API."),
		  bullet("IReadOnlyList<T>: usada en DTOs/respuestas como `IReadOnlyList<BankDto>` para evitar que el consumidor agregue elementos al contrato."),
		  P("`get; set;` es una propiedad autoimplementada. EF Core la usa para leer/escribir el estado mapeado. La encapsulación real aquí se logra por capas, DTOs y servicios; las entidades no usan setters privados de forma generalizada.", "Bodyx"),
		  P("Fluent API y DataAccess", "H2x"),
		  code(lines("CreditFlow.DataAccess/Configurations/EntityConfigurations/BpoBankingConfigurations.cs", 7, 23), "BankConfiguration:7-23"),
		  bullet("ToTable define tabla y schema; HasKey define la PK; IsRequired convierte una propiedad en obligatoria; HasMaxLength limita la columna; HasPrecision evita errores de escala monetaria."),
		  bullet("El índice `{ TenantId, Code }` es compuesto y único solamente para filas no eliminadas: permite reutilizar un código después de soft-delete y mantiene unicidad dentro de la empresa."),
		  code(lines("CreditFlow.DataAccess/Configurations/EntityConfigurations/PortfolioAccountConfiguration.cs", 35, 45), "PortfolioAccountConfiguration:35-45"),
		  P("`DeleteBehavior.Restrict` protege trazabilidad financiera: no permite borrar un tenant, banco, cliente, cuenta o usuario si existen referencias dependientes. No se usa Cascade indiscriminadamente porque un borrado físico accidental podría eliminar historial. La excepción intencional es `AttendanceBreak -> AttendanceLog` con Cascade, donde las pausas pertenecen al log.", "Bodyx"),
		  P("Genéricos, Task y helpers", "H2x"),
		  code(read("CreditFlow.DataAccess/Helpers/EntityHelper.cs"), "CreditFlow.DataAccess/Helpers/EntityHelper.cs:1-20"),
		  P("EntityHelper inspecciona el modelo runtime mediante EntityEntry. `HasProp` pregunta si EF conoce la propiedad; `TrySet` solo asigna si existe. Esto permite código defensivo para modelos con columnas opcionales/evolutivas. En este checkout no tiene referencias de uso detectables; es una utilidad disponible, no una pieza activa del flujo principal.", "Bodyx"),
		  code("public class BaseRepository<TEntity> : IBaseRepository<TEntity>\n    where TEntity : BaseEntity", "BaseRepository.cs:7-8"),
		  P("`where TEntity : BaseEntity` restringe el tipo genérico a entidades que tienen Id, IsDeleted y auditoría. Así el repositorio puede usar `x.Id` y `x.IsDeleted` con seguridad de compilación.", "Bodyx"),
		  P("`Task<T>` representa una operación asíncrona que terminará con un T. `CancellationToken cancellationToken = default` permite cancelar la consulta si el cliente desconecta o si el host se apaga. El token se propaga hasta `FirstOrDefaultAsync`, `AnyAsync`, `ToListAsync`, `SaveChangesAsync` y transacciones de EF Core.", "Bodyx"), PageBreak()]

# 3 LINQ repository
story += [P("3. BaseRepository, LINQ y EF Core", "H1x"),
		  P("Código completo real", "H2x")]
story += code(read("CreditFlow.DataAccess/Repositories/Concrete/BaseRepository.cs"), "CreditFlow.DataAccess/Repositories/Concrete/BaseRepository.cs:1-31")
story += [P("Lectura paso a paso", "H2x"),
		  bullet("AsNoTracking(): desactiva el change tracker para consultas de solo lectura; reduce memoria y coste de tracking."),
		  bullet("FirstOrDefaultAsync(): devuelve la primera coincidencia o null; el filtro combina Id y soft-delete."),
		  bullet("AnyAsync(): responde si existe al menos una fila; no materializa entidades. El patrón `return await query.AnyAsync(cancellationToken);` es ideal para validaciones de existencia."),
		  bullet("Contains(): se traduce normalmente a IN o a LIKE según la forma del predicado; aparece en búsquedas y listas de IDs."),
		  bullet("OrderByDescending(): ordena de mayor a menor, por ejemplo fecha de creación o mora."),
		  bullet("Include()/ThenInclude(): cargan navegaciones relacionadas; por ejemplo cuota -> préstamo -> tenant."),
		  bullet("Substring()/StartsWith(): usados para extraer o filtrar números secuenciales de préstamos; el proveedor intenta traducirlos a SQL."),
		  bullet("Equals(): comparaciones explícitas, incluyendo comparaciones case-insensitive cuando se usa StringComparison en memoria; hay que distinguirlas de expresiones traducibles por EF."),
		  P("Paginación y Math.Ceiling", "H2x"),
		  code(read("CreditFlow.Common/Models/Pagination/PagedResponse.cs"), "PagedResponse.cs:1-14"),
		  P("`TotalPages = Ceiling(TotalCount / PageSize)` redondea hacia arriba: 21 registros con tamaño 10 necesitan 3 páginas, no 2. En la API moderna también existe PagedResponseDto, que añade HasPreviousPage y HasNextPage.", "Bodyx"),
		  code(read("CreditFlow.DataAccess/Repositories/Concrete/ClientRepository.cs"), "ClientRepository.cs:12-27"),
		  P("Ese método construye IQueryable sin ejecutar inmediatamente; agrega filtros opcionales y ejecuta SQL solo al llegar a AnyAsync. La ventaja es que SQL Server devuelve un booleano de existencia y no una entidad completa.", "Bodyx"),
		  P("Un detalle de entrevista: IQueryableExtensions.ToPagedResponse usa Count(), Skip(), Take() y ToList() síncronos. Los repositorios principales usan la variante asíncrona con CountAsync/ToListAsync, por lo que no conviene afirmar que toda la paginación usa un único helper.", "Bodyx"), PageBreak()]

# 4 Multi tenant exact
story += [P("4. Multi-tenancy, soft-delete y Expression Trees", "H1x"),
		  P("CreditFlowDbContext crea un filtro para todas las entidades que implementan ITenantEntity. El objetivo es que el desarrollador no tenga que recordar siempre `Where(x => x.TenantId == tenantId)`; además, ApplyTenantRules protege las escrituras.", "Bodyx"),
		  code(lines("CreditFlow.DataAccess/CreditFlowDbContext.cs", 66, 88), "CreditFlowDbContext.cs:66-88"),
		  P("Explicación línea por línea", "H2x"),
		  bullet("`Expression.Parameter(entityType.ClrType, \"entity\")`: crea el parámetro de la lambda, por ejemplo `entity`."),
		  bullet("`Expression.Property(parameter, nameof(ITenantEntity.TenantId))`: representa `entity.TenantId`."),
		  bullet("`Expression.Property(parameter, nameof(BaseEntity.IsDeleted))`: representa `entity.IsDeleted`."),
		  bullet("`Expression.Constant(this)`: captura el DbContext para leer el tenant actual y saber si es SuperAdmin."),
		  bullet("`Expression.Property(context, nameof(CurrentTenantId))`: representa el `int?` del claim tenant_id."),
		  bullet("`HasValue` comprueba que existe tenant; `Value` obtiene el int nullable ya validado."),
		  bullet("`Expression.Equal(tenantId, currentTenantValue)`: construye `entity.TenantId == CurrentTenantId.Value`."),
		  bullet("`Expression.Property(context, nameof(IsSuperAdmin))`: obtiene el bypass administrativo explícito."),
		  bullet("`OrElse(isSuperAdmin, AndAlso(hasTenant, tenantMatches))`: permite SuperAdmin o exige tenant presente y coincidente."),
		  bullet("`AndAlso(Not(isDeleted), tenantScope)`: combina soft-delete y aislamiento."),
		  bullet("`SetQueryFilter(filter)`: registra la expresión como filtro global EF Core."),
		  code(lines("CreditFlow.DataAccess/CreditFlowDbContext.cs", 105, 159), "CreditFlowDbContext.cs:105-159"),
		  P("La relación de seguridad es: JwtTokenGenerator emite tenant_id → CurrentUserService lo lee → DbContext lo usa en el filtro y en SaveChanges. Los workers y seeder usan AllowCrossTenantOperations/IgnoreQueryFilters de forma explícita porque procesan varios tenants. Es importante no decir que cada acceso está exclusivamente protegido por el filtro: BpoCrmService y otros servicios también agregan TenantId y validan asignación de collector.", "Bodyx"), PageBreak()]

# 5 Pipeline/security
story += [P("5. DI, pipeline HTTP, errores y seguridad", "H1x"),
		  P("Inyección de dependencias", "H2x"),
		  code(read("CreditFlow.Service/Configurations/DependencyInjection/ServicesConfiguration.cs"), "ServicesConfiguration.cs:1-60"),
		  bullet("DbContext, repositorios, servicios y CurrentUserService son Scoped. Mapper y JwtTokenGenerator son Singleton. Los workers son HostedService y crean un scope interno."),
		  P("GlobalExceptionFilterAttribute", "H2x"),
		  code(read("CreditFlow/Filters/GlobalExceptionFilterAttribute.cs"), "GlobalExceptionFilterAttribute.cs:1-95"),
		  P("Devuelve un `ErrorResponse` con Code, Message y StatusCode: concurrencia 409, BusinessException con su status, KeyNotFound 404 e inesperados 500. Es un filtro MVC centralizado, no middleware.", "Bodyx"),
		  P("JWT y claims", "H2x"),
		  code(read("CreditFlow.Service/Helpers/JwtTokenGenerator.cs"), "JwtTokenGenerator.cs:1-33"),
		  P("`Sub`, NameIdentifier y UserId identifican al usuario; Name/Username permiten auditoría; Role alimenta RequireRole; tenant_id alimenta CurrentUserService. SymmetricSecurityKey usa Jwt:Key y HmacSha256 firma el token; la expiración se calcula desde DateTime.UtcNow.", "Bodyx"),
		  P("`RequireTenant` y `RequireUser` no son middleware ni filtros globales. Son métodos privados de AttendanceService, BpoCrmService, PortfolioService y otros servicios: si falta el claim, lanzan BusinessException 403 o 401. El `[Authorize(Policy = ...)]` ocurre antes, en el pipeline, y limita el rol; RequireTenant/RequireUser valida el contexto necesario para el caso de uso.", "Bodyx"),
		  P("Program.cs completo explicado por bloques", "H2x"),
		  bullet("builder y Serilog: crea la aplicación, carga configuración y conecta logging estructurado."),
		  bullet("Controllers/Swagger: registra filtro global, camelCase, OpenAPI y esquema Bearer."),
		  bullet("RegisterDependencies/health/workers: compone capas, health checks SQL Server y dos BackgroundService."),
		  bullet("Authentication/Authorization: valida firma, lifetime y policies RBAC; OnForbidden devuelve JSON 403."),
		  bullet("CORS: allowlist desde Cors:AllowedOrigins; si está vacío o `*`, permite cualquier origen."),
		  bullet("Build/seed: Swagger solo en Development; Seed ejecuta DatabaseSeeder.SeedAsync, que aplica migraciones y datos iniciales."),
		  bullet("Pipeline: health/root públicos, Serilog request logging, HTTPS, CORS, Authentication, Authorization y Controllers. El orden permite que User esté poblado antes de autorización."),
		  P("El código completo real de Program.cs está incluido en el Apéndice B para estudiarlo sin depender de un resumen.", "Bodyx"), PageBreak()]

# 6 workers/WFM
story += [P("6. Background workers y WFM/asistencia", "H1x"),
		  P("BrokenPromiseWorker", "H2x"),
		  code(read("CreditFlow.Service/Workers/BrokenPromiseWorker.cs"), "BrokenPromiseWorker.cs:1-87"),
		  P("Cada seis horas busca promesas vencidas, verifica con AnyAsync si existe un pago no reversado y Reconciled dentro de la ventana, y si no existe devuelve la cuenta a Pending, agenda callback y agrega PortfolioAuditLog. Usa IgnoreQueryFilters y AllowCrossTenantOperations porque procesa todo el sistema.", "Bodyx"),
		  P("OverdueInstallmentWorker", "H2x"),
		  code(read("CreditFlow.Service/Workers/OverdueInstallmentWorker.cs"), "OverdueInstallmentWorker.cs:1-172"),
		  P("Lee Workers:OverdueInstallmentsIntervalMinutes, usa PeriodicTimer, crea scope, marca cuotas vencidas, calcula late fee, actualiza préstamos/clientes y procesa planes de pago. Si el servidor se reinicia, los workers vuelven a iniciar con la aplicación; no hay una cola externa ni scheduler durable en el repositorio. La lógica se vuelve a evaluar desde el estado persistido.", "Bodyx"),
		  P("AttendanceLog y operación agente-supervisor", "H2x"),
		  code(read("CreditFLow.Domain/Entities/WorkforceEntities.cs"), "WorkforceEntities.cs:6-64"),
		  P("El agente usa `/api/attendance/clock-in`, `clock-out`, `breaks/start`, `breaks/end`, `my-status` y live-status. AttendanceService calcula horario local, tolerancia, tardanza, salida temprana y pausas. `EnsureCollectorOperationalAsync` bloquea gestión de casos y pagos si el collector no inició jornada o tiene una pausa abierta. Supervisor/WFM usa schedules, live-board, monitor, notices, summary y justificaciones.", "Bodyx"), PageBreak()]

# 7 vertical bank/client phone
story += [P("7. Vertical slice: Bank y ClientPhone", "H1x"),
		  P("Flujo", "H2x"),
		  code("GET/POST /api/banks\n  -> BpoConfigController\n  -> IBpoCrmService / BpoCrmService\n  -> RequireTenant + normalización + AnyAsync\n  -> CreditFlowDbContext.Banks\n  -> filtro TenantId/IsDeleted + SQL Server\n  -> BankDto\n\nClientPhone se crea como parte del import de cartera o se gestiona desde BpoCrmService; pertenece a Client mediante ClientId.", "Controller y BpoCrmService"),
		  P("Entity y configuración", "H2x"),
		  code(read("CreditFLow.Domain/Entities/Bank.cs"), "Bank.cs:1-21"),
		  code(lines("CreditFlow.DataAccess/Configurations/EntityConfigurations/BpoBankingConfigurations.cs", 7, 40), "BpoBankingConfigurations.cs:7-40"),
		  P("Bank es tenant-owned y tiene colecciones de batches, cuentas y catálogo de tarjetas. ClientPhone registra tipo, estado, primaria, WhatsApp, verificación e intentos; la relación Client -> Phones es una navegación ICollection.", "Bodyx"),
		  P("Servicio y controller reales", "H2x"),
		  code(lines("CreditFlow.Service/Services/Concrete/BpoCrmService.cs", 62, 100), "BpoCrmService.cs:62-100"),
		  code(read("CreditFlow/Controllers/BpoConfigController.cs"), "BpoConfigController.cs:1-69"),
		  P("Respuesta para el entrevistador", "H2x"),
		  callout("Cuando un administrador llama POST /api/banks, ASP.NET valida el JWT y la policy AdminOnly; el controller delega. BpoCrmService obtiene el tenant del claim, normaliza Code/Name, consulta AnyAsync para detectar duplicado, crea Bank con ese TenantId y SaveChanges dispara auditoría y reglas multi-tenant. La respuesta se proyecta manualmente a BankDto. No hay un BankRepository específico en este checkout."), PageBreak()]

# 8 Client360/CardLead
story += [P("8. Vertical slice: Client 360° y CardLead", "H1x"),
		  P("Client 360° combina cliente, teléfonos, cuentas de cartera, leads y métricas de pagos conciliados/reportados. Es una composición de consultas dentro de BpoCrmService, no una entidad materializada única.", "Bodyx"),
		  code("GET /api/bpo/clients/{id}/360\n  -> BpoCrmService.GetClient360Async\n  -> RequireTenant + EnsureClientAccessAsync\n  -> Client + Phones + PortfolioAccounts + CardLeads + payments\n  -> proyecciones LINQ y DTO Client360Dto\n  -> response", "Flujo real de BpoCrmService"),
		  code(lines("CreditFLow.Domain/Entities/Client.cs", 5, 27), "Client.cs:5-27"),
		  code(lines("CreditFlow.Service/Services/Concrete/BpoCrmService.cs", 404, 465), "BpoCrmService.cs:404-465"),
		  P("El servicio filtra cuentas por collector cuando el usuario tiene ese rol y calcula `reconciledPaid` solo con PaymentReconciliationStatus.Reconciled; también separa reportedPending. Esto evita inflar recuperación con pagos todavía no conciliados.", "Bodyx"),
		  P("CardLead", "H2x"),
		  code(read("CreditFLow.Domain/Entities/CardLead.cs"), "CardLead.cs:1-35"),
		  code(lines("CreditFlow.DataAccess/Configurations/EntityConfigurations/BpoBankingConfigurations.cs", 66, 87), "BpoBankingConfigurations.cs:66-87"),
		  code(read("CreditFlow/Controllers/CardLeadsController.cs"), "CardLeadsController.cs:1-50"),
		  code(lines("CreditFlow.Service/Services/Concrete/BpoCrmService.cs", 746, 797), "BpoCrmService.cs:746-797"),
		  P("El agente puede crear/mover un lead si la policy lo permite; un collector solo puede operar leads asignados. El cambio de etapa valida motivo para Rejected, actualiza fechas y registra PortfolioAuditLog.", "Bodyx"),
		  callout("Respuesta corta: el endpoint nunca confía en un clientId o agentId aislado; comprueba tenant, asignación y estado. El DTO se construye tras guardar para devolver las navegaciones actuales. El acceso es DbContext directo, no repository.") , PageBreak()]

# 9 Portfolio
story += [P("9. Vertical slice: PortfolioBatch / PortfolioAccount e importación upsert", "H1x"),
		  P("Flujo de importación", "H2x"),
		  code("multipart POST /api/portfolios/import\n  -> PortfoliosController.Import\n  -> PortfolioService.ImportAsync\n  -> ReadRowsAsync / BuildPreview / validación\n  -> resolver Bank\n  -> crear PortfolioBatch\n  -> cargar existentes por DocumentNumber y (BankId, ExternalAccountNumber)\n  -> HashSet de duplicados del archivo\n  -> upsert Client + ClientPhone + PortfolioAccount\n  -> SaveChanges / DTO PortfolioBatchDto", "PortfoliosController.cs y PortfolioService.cs"),
		  code(read("CreditFLow.Domain/Entities/PortfolioBatch.cs"), "PortfolioBatch.cs:1-30"),
		  code(read("CreditFLow.Domain/Entities/PortfolioAccount.cs"), "PortfolioAccount.cs:1-54"),
		  code(read("CreditFlow.DataAccess/Configurations/EntityConfigurations/PortfolioAccountConfiguration.cs"), "PortfolioAccountConfiguration.cs:1-48"),
		  P("La unicidad real combina tenant, batch y cuenta externa; cuando BankId existe también hay índice único `{ TenantId, BankId, ExternalAccountNumber }` filtrado. El servicio además usa diccionarios en memoria y `seenAccountsInFile` para reducir consultas repetidas y omitir duplicados dentro del mismo archivo.", "Bodyx"),
		  code(lines("CreditFlow.Service/Services/Concrete/PortfolioService.cs", 34, 104), "PortfolioService.cs:34-104"),
		  code(lines("CreditFlow.Service/Services/Concrete/PortfolioService.cs", 142, 197), "PortfolioService.cs:142-197"),
		  P("Gestión 360° y cola del agente", "H2x"),
		  code(read("CreditFlow/Controllers/PortfoliosController.cs"), "PortfoliosController.cs:1-87"),
		  P("GetClient360Async en BpoCrmService compone información de cartera y tarjetas; PortfolioService proporciona my-summary, my-assignments, my-queue, acciones, reasignación y planes. La prioridad de cola ordena promesas vencidas/hoy, mora, deuda y fecha de última acción.", "Bodyx"),
		  callout("Respuesta de entrevista: el upsert no depende solo de un `if` en C#. La base protege la unicidad con índices filtrados y el servicio prepara diccionarios por claves normalizadas. Para escalar, revisaría el tamaño de los diccionarios, procesamiento por lotes, transacción completa y concurrencia entre dos importaciones simultáneas."), PageBreak()]

# 10 payments
story += [P("10. Vertical slice: PortfolioAccountPayment y conciliación", "H1x"),
		  P("La entidad separa el hecho reportado del hecho reconciliado con PaymentReconciliationStatus: Reported, Reconciled o Rejected. El collector puede registrar un pago reportado; supervisor/admin lo crea directamente como Reconciled.", "Bodyx"),
		  code(read("CreditFLow.Domain/Entities/PortfolioPaymentPlan.cs"), "PortfolioPaymentPlan.cs:43-72"),
		  code(lines("CreditFlow.DataAccess/Configurations/EntityConfigurations/PortfolioPaymentPlanConfiguration.cs", 42, 64), "PortfolioPaymentPlanConfiguration.cs:42-64"),
		  code("POST /api/portfolios/accounts/{accountId}/payments\n  -> PortfoliosController\n  -> PortfolioService.RegisterAccountPaymentAsync\n  -> RequireTenant/User + ownership + attendance\n  -> idempotency lookup\n  -> active payment plan\n  -> transaction\n  -> PaymentReconciliationStatus.Reported/Reconciled\n  -> SaveChanges + DTO", "Flujo real"),
		  code(lines("CreditFlow.Service/Services/Concrete/PortfolioService.cs", 732, 809), "PortfolioService.cs:732-809"),
		  P("Los KPIs BPO de BpoCrmService suman `ReconciledRecovered` solo cuando `ReconciliationStatus == Reconciled`; total reported se mantiene separado. BrokenPromiseWorker también exige pago reconciliado para no romper una promesa. Esta es una decisión de consistencia de negocio, no solo un enum.", "Bodyx"),
		  P("La operación usa IdempotencyKey, evidencia Base64 con límite, transacción y relación opcional con un plan. La configuración agrega unicidad por tenant y key para prevenir duplicados activos.", "Bodyx"),
		  callout("Respuesta corta: Reported significa que el agente o portal informó el pago; Reconciled significa que el sistema lo aprobó para KPIs y recuperación. Así el dashboard no se infla antes de la validación bancaria."), PageBreak()]

# 11 attendance
story += [P("11. Vertical slice: AttendanceLog y operación del agente", "H1x"),
		  code("POST /api/attendance/clock-in\n  -> AttendanceController\n  -> AttendanceService.ClockInAsync\n  -> RequireTenant + RequireUser + schedule\n  -> hora local + tolerancia + late minutes\n  -> AttendanceLog + SaveChanges\n  -> MyAttendanceStatusDto", "AttendanceController.cs y AttendanceService.cs"),
		  code(lines("CreditFlow.Service/Services/Concrete/AttendanceService.cs", 26, 89), "AttendanceService.cs:26-89"),
		  code(lines("CreditFlow.Service/Services/Concrete/AttendanceService.cs", 133, 181), "AttendanceService.cs:133-181"),
		  P("`AttendanceLogConfiguration` hace única la combinación TenantId/UserId/WorkDate para evitar dos jornadas del mismo agente en el mismo día. Las pausas tienen relación Cascade con el log. `EnsureCollectorOperationalAsync` es un guard de negocio reutilizado por pagos y operaciones: sin clock-in o con break activo, el collector recibe 403.", "Bodyx"),
		  P("Supervisor: `CanManageWfm` permite schedules, live board, monitor, summary y justificaciones. Agente: `CanWorkAssignedPortfolio` permite autoservicio y live-status. El usuario se toma del JWT, no de un userId enviado por el cliente en los endpoints de autoservicio.", "Bodyx"), PageBreak()]

# 12 differentiators
story += [P("12. Diferenciadores arquitectónicos y límites reales", "H1x"),
		  P("Lo que te hace destacar", "H2x"),
		  bullet("Multi-tenancy automático mediante Expression Trees: el filtro se aplica a todas las entidades ITenantEntity y se complementa con reglas de escritura."),
		  bullet("Soft-delete y auditoría: BaseEntity, ApplyAuditFields, PortfolioAuditLog y acciones de cambio de etapa/estado."),
		  bullet("Reported vs Reconciled: el KPI de recuperación solo considera dinero conciliado."),
		  bullet("Upsert de cartera: normalización, diccionarios, HashSet de duplicados e índices únicos filtrados."),
		  bullet("Workers desacoplados del request: promesas vencidas y mora se procesan con BackgroundService y scopes propios."),
		  bullet("WFM operacional: la jornada y las pausas son una precondición real para que un collector gestione casos o pagos."),
		  P("Matices honestos para una entrevista senior", "H2x"),
		  bullet("Los módulos BPO/portfolio/attendance usan DbContext directamente en servicios; los módulos tradicionales usan repositorios. No afirmes uniformidad que el código no tiene."),
		  bullet("`IgnoreQueryFilters()` es un bypass potente usado por workers, seed y operaciones administrativas; merece auditoría y pruebas de seguridad."),
		  bullet("No hay scheduler externo ni cola durable: al reiniciar, los workers vuelven a ejecutar desde el estado persistido."),
		  bullet("`EntityHelper` existe pero no tiene uso detectado; presentarlo como helper disponible, no como parte activa de SaveChanges."),
		  bullet("CORS permite `*` si no se configura; Jwt:Key y seed deben externalizarse en producción."),
		  bullet("El repositorio no contiene suite automatizada de tests; es una mejora prioritaria."),
		  PageBreak()]

# 13 questions
story += [P("13. 15 preguntas trampa de entrevista técnica", "H1x")]
questions = [
	("¿Es Clean Architecture?", "No estrictamente. Es N-capas pragmática; BussinesLogic referencia DataAccess y algunos servicios usan DbContext directo."),
	("¿Dónde se aplica el tenant?", "En CurrentUserService desde tenant_id, en filtros globales del DbContext y en ApplyTenantRules; además hay validaciones explícitas en servicios."),
	("¿Qué evita que un pago reporte dinero dos veces?", "IdempotencyKey más índice único filtrado; la operación está en transacción."),
	("¿Reported es igual a Reconciled?", "No. Reported es informado; Reconciled está validado y sí entra en recuperación/KPIs."),
	("¿Por qué Restrict?", "Protege historial financiero y evita cascadas destructivas; solo se usa Cascade donde la dependencia es propiedad, como breaks de attendance."),
	("¿Qué hace AsNoTracking?", "Evita tracking en lecturas, reduciendo memoria y coste cuando no se editará la entidad."),
	("¿Qué hace AnyAsync?", "Pregunta existencia en SQL sin materializar una entidad; es el patrón correcto para duplicados y permisos."),
	("¿Qué hace Math.Ceiling en paginación?", "Redondea páginas hacia arriba; 21 elementos a 10 por página son 3 páginas."),
	("¿RequireTenant es middleware?", "No. Es método privado de servicios que valida claims; middleware/pipeline maneja autenticación y autorización."),
	("¿Qué pasa al reiniciar el servidor?", "BackgroundService se vuelve a iniciar; no existe scheduler durable externo, por eso la lógica se recalcula desde BD."),
	("¿Cómo evita el sistema que un collector vea otro cliente?", "EnsureClientAccessAsync comprueba cartera o lead asignado; además se filtra tenant y se limita por AssignedCollectorId."),
	("¿Cómo se calcula una tardanza?", "ClockIn usa horario local, StartTime y GracePeriodMinutes; calcula minutos con Math.Ceiling."),
	("¿AutoMapper proyecta SQL automáticamente aquí?", "No siempre. LoanProfile mapea objetos; los servicios también hacen Select explícito. Include y proyecciones determinan la carga real."),
	("¿Por qué se usa ICollection en entidades?", "Para navegaciones mutables que EF Core materializa; DTOs exponen IReadOnlyList cuando el consumidor solo debe leer."),
	("¿Qué mejorarías primero?", "Tests de integración multi-tenant/pagos, índices y concurrencia del import, observabilidad, secretos/CORS y cola durable para workers."),
]
for q, a in questions:
	story += [P(f"<b>{escape(q)}</b>", "H2x"), P(escape(a), "Bodyx")]
story += [PageBreak()]

# Appendices with exact full source
story += [P("Apéndice A. Código completo real de BaseRepository", "H1x")]
story += code(read("CreditFlow.DataAccess/Repositories/Concrete/BaseRepository.cs"), "CreditFlow.DataAccess/Repositories/Concrete/BaseRepository.cs")
story += [P("Lectura rápida", "H2x"),
		  bullet("La restricción where TEntity : BaseEntity permite reutilizar Id e IsDeleted."),
		  bullet("Delete no elimina físicamente: marca IsDeleted = true y deja que EF guarde el cambio."),
		  bullet("SaveChangesAsync delega en el DbContext, que antes aplica tenant y auditoría."), PageBreak()]

story += [P("Apéndice B. Program.cs completo real", "H1x"),
		  P("Se inserta el archivo completo del checkout actual para estudiar el orden exacto de composición, autenticación, policies, CORS, seed, health checks y pipeline.", "Bodyx")]
story += code(read("CreditFlow/Program.cs"), "CreditFlow/Program.cs completo")
story += [P("Referencias de estudio", "H2x"),
		  bullet("Program.cs:1-203 — host, DI, JWT, policies, CORS, Swagger, seed y pipeline."),
		  bullet("CreditFlowDbContext.cs:66-159 — filtro global, reglas tenant y auditoría."),
		  bullet("ServicesConfiguration.cs:19-56 — registros y lifetimes."),
		  bullet("BpoCrmService.cs, PortfolioService.cs y AttendanceService.cs — vertical slices y reglas de operación."),
		  P("Fin del documento", "Smallx")]


def flatten(items):
	result = []
	for item in items:
		if isinstance(item, list):
			result.extend(flatten(item))
		else:
			result.append(item)
	return result


doc = InterviewDoc(str(OUT))
doc.build(flatten(story))
print(f"Generated {OUT} ({OUT.stat().st_size} bytes)")
