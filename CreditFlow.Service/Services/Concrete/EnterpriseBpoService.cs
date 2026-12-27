using ClosedXML.Excel;
using CreditFlow.BussinesLogic.Dtos.Bpo;
using CreditFlow.BussinesLogic.Services.Abstract;
using CreditFlow.Common.Constants;
using CreditFlow.Common.Enums;
using CreditFlow.Common.Exceptions;
using CreditFlow.Common.Services;
using CreditFlow.DataAccess;
using CreditFlow.Domain.Entities;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using System.Globalization;
using System.Net;
using System.Security.Cryptography;
using System.Text;

namespace CreditFlow.BussinesLogic.Services.Concrete
{
    public class EnterpriseBpoService : IEnterpriseBpoService
    {
        private readonly CreditFlowDbContext _context;
        private readonly ICurrentUserService _currentUser;

        public EnterpriseBpoService(CreditFlowDbContext context, ICurrentUserService currentUser)
        {
            _context = context;
            _currentUser = currentUser;
        }

        private int RequireTenant() => _currentUser.TenantId ?? throw new BusinessException("TENANT_REQUIRED", "El tenant activo es obligatorio.", HttpStatusCode.Forbidden);
        private int RequireUser() => _currentUser.UserId ?? throw new BusinessException("AUTH_REQUIRED", "Usuario autenticado requerido.", HttpStatusCode.Unauthorized);
        private bool IsCollector() => string.Equals(_currentUser.Role, AppRoles.Collector, StringComparison.OrdinalIgnoreCase);

        // 1. POWER DIALER ("SIGUIENTE CASO")
        public async Task<PowerDialerNextDto> GetNextPowerDialerCaseAsync(int? currentClientId = null, CancellationToken ct = default)
        {
            var tenantId = RequireTenant();
            var userId = RequireUser();
            var tomorrow = DateTime.UtcNow.Date.AddDays(1);

            var q = _context.PortfolioAccounts.AsNoTracking()
                .Where(a => a.TenantId == tenantId && !a.IsDeleted &&
                            a.ClientId != null &&
                            a.Status != PortfolioAccountStatus.Paid &&
                            a.Status != PortfolioAccountStatus.Returned &&
                            a.LifecycleStatus != CaseLifecycleStatus.Returned);

            if (IsCollector())
                q = q.Where(a => a.AssignedCollectorId == userId);

            if (currentClientId.HasValue)
                q = q.Where(a => a.ClientId != currentClientId.Value);

            var totalRemaining = await q.CountAsync(ct);
            var next = await q
                .OrderBy(a => a.NextCallbackDate != null && a.NextCallbackDate < tomorrow ? 0
                    : a.NextPromiseDate != null && a.NextPromiseDate < tomorrow ? 1
                    : a.DaysPastDue >= 60 ? 2 : 3)
                .ThenBy(a => a.NextCallbackDate ?? a.NextPromiseDate ?? DateTime.MaxValue)
                .ThenByDescending(a => a.DaysPastDue)
                .ThenByDescending(a => a.TotalDebt)
                .Select(a => new
                {
                    a.Id, a.ClientId, a.DebtorName, a.ExternalAccountNumber,
                    a.NextCallbackDate, a.NextPromiseDate, a.DaysPastDue
                })
                .FirstOrDefaultAsync(ct);

            if (next == null)
                return new PowerDialerNextDto { HasNext = false, RemainingInQueue = 0 };

            var reason = next.NextCallbackDate.HasValue && next.NextCallbackDate.Value < tomorrow
                ? "Callback programado para hoy/vencido"
                : next.NextPromiseDate.HasValue && next.NextPromiseDate.Value < tomorrow
                    ? "Promesa de pago por vencer o vencida"
                    : next.DaysPastDue >= 60
                        ? $"Mora crítica ({next.DaysPastDue} días)"
                        : "Siguiente cuenta priorizada por saldo";

            return new PowerDialerNextDto
            {
                HasNext = true,
                ClientId = next.ClientId,
                AccountId = next.Id,
                DebtorName = next.DebtorName,
                ExternalAccountNumber = next.ExternalAccountNumber,
                Reason = reason,
                RemainingInQueue = totalRemaining
            };
        }

        // 2. COMPLIANCE BANCARIO (HORARIO LEGAL Y LÍMITE DE CONTACTOS)
        public async Task<ComplianceCheckDto> CheckClientComplianceAsync(int clientId, CancellationToken ct = default)
        {
            var tenantId = RequireTenant();
            var today = DateTime.UtcNow.Date;
            // Zona horaria dinámica por Tenant desde SystemSettings (fallback AST UTC-4)
            var tzSetting = await _context.SystemSettings.AsNoTracking()
                .Where(s => s.TenantId == tenantId && !s.IsDeleted && s.Key == "TimeZone")
                .Select(s => s.Value)
                .FirstOrDefaultAsync(ct);
            int localHour;
            try
            {
                var tz = !string.IsNullOrWhiteSpace(tzSetting) ? TimeZoneInfo.FindSystemTimeZoneById(tzSetting.Trim()) : null;
                localHour = tz != null ? TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, tz).Hour : DateTime.UtcNow.AddHours(-4).Hour;
            }
            catch
            {
                localHour = DateTime.UtcNow.AddHours(-4).Hour;
            }

            var bank = await _context.PortfolioAccounts.AsNoTracking()
                .Include(a => a.Bank)
                .Where(a => a.TenantId == tenantId && !a.IsDeleted && a.ClientId == clientId && a.Bank != null)
                .Select(a => a.Bank!)
                .FirstOrDefaultAsync(ct);

            var startHour = bank != null && (bank.LegalContactStartHour > 0 || bank.LegalContactEndHour > 0)
                ? bank.LegalContactStartHour
                : 8;
            var endHour = bank != null && (bank.LegalContactStartHour > 0 || bank.LegalContactEndHour > 0)
                ? bank.LegalContactEndHour
                : 20;
            var maxDaily = bank != null && bank.MaxDailyContactsPerClient > 0
                ? bank.MaxDailyContactsPerClient
                : 3;

            var contactsToday = await _context.PortfolioAccountActions.AsNoTracking()
                .CountAsync(a => a.TenantId == tenantId && !a.IsDeleted && a.ActionDate >= today && a.PortfolioAccount.ClientId == clientId, ct);

            var withinHours = localHour >= startHour && localHour < endHour;
            var limitReached = contactsToday >= maxDaily;
            string? warning = null;
            if (!withinHours)
                warning = $"Fuera de horario legal bancario ({startHour:00}:00 - {endHour:00}:00). Evite llamar ahora.";
            else if (limitReached)
                warning = $"Límite diario de contacto alcanzado ({contactsToday}/{maxDaily} gestiones hoy).";

            return new ComplianceCheckDto
            {
                ClientId = clientId,
                IsWithinLegalHours = withinHours,
                LegalStartHour = startHour,
                LegalEndHour = endHour,
                ContactsToday = contactsToday,
                MaxDailyContacts = maxDaily,
                LimitReached = limitReached,
                WarningMessage = warning
            };
        }

        // 3. CONCILIACIÓN MASIVA POR ARCHIVO DE PAGOS DEL BANCO (CSV / XLSX)
        public async Task<BatchReconciliationResultDto> ReconcileBankFileAsync(IFormFile file, CancellationToken ct = default)
        {
            if (file == null || file.Length == 0)
                throw new BusinessException("REC_FILE_001", "Debe subir un archivo CSV o XLSX.", HttpStatusCode.BadRequest);

            var tenantId = RequireTenant();
            var userId = RequireUser();
            var rows = await ParseFlatRowsAsync(file, ct);

            int reconciledExisting = 0, createdReconciled = 0;
            decimal totalAmount = 0m;
            var unmatched = new List<string>();

            var accountList = await _context.PortfolioAccounts
                .Where(a => a.TenantId == tenantId && !a.IsDeleted)
                .OrderByDescending(a => a.Id)
                .ToListAsync(ct);

            var accounts = accountList
                .GroupBy(a => a.ExternalAccountNumber.Trim().ToUpperInvariant())
                .ToDictionary(g => g.Key, g => g.First());

            var reportedPayments = await _context.PortfolioAccountPayments
                .Where(p => p.TenantId == tenantId && !p.IsDeleted && !p.IsReversed && p.ReconciliationStatus == PaymentReconciliationStatus.Reported)
                .ToListAsync(ct);

            var existingReconciledKeys = (await _context.PortfolioAccountPayments
                .AsNoTracking()
                .Where(p => p.TenantId == tenantId && !p.IsDeleted && !p.IsReversed && p.ReconciliationStatus == PaymentReconciliationStatus.Reconciled)
                .Select(p => new { p.PortfolioAccountId, p.ReferenceNumber, p.Amount })
                .ToListAsync(ct))
                .Select(p => $"{p.PortfolioAccountId}|{(p.ReferenceNumber ?? string.Empty).Trim().ToUpperInvariant()}|{p.Amount:0.00}")
                .ToHashSet(StringComparer.Ordinal);

            var seq = await _context.PortfolioAccountPayments.CountAsync(p => p.TenantId == tenantId, ct);
            await using var tx = await _context.Database.BeginTransactionAsync(ct);

            for (var i = 0; i < rows.Count; i++)
            {
                var r = rows[i];
                var accNum = Pick(r, "cuenta", "externalaccountnumber", "account", "tarjeta").Trim();
                var refNum = Pick(r, "referencia", "referencenumber", "comprobante", "voucher").Trim();
                var amtRaw = Pick(r, "monto", "amount", "pago", "valor").Trim();

                if (string.IsNullOrWhiteSpace(accNum) || !decimal.TryParse(amtRaw, NumberStyles.Any, CultureInfo.InvariantCulture, out var amt) || amt <= 0)
                {
                    unmatched.Add($"Fila {i + 2}: cuenta o monto inválido.");
                    continue;
                }

                if (!accounts.TryGetValue(accNum.ToUpperInvariant(), out var account))
                {
                    unmatched.Add($"Fila {i + 2}: cuenta {accNum} no existe en cartera.");
                    continue;
                }

                var normalizedRef = string.IsNullOrWhiteSpace(refNum) ? "BANK-FILE" : refNum.Trim();
                var idempotencyKey = $"{account.Id}|{normalizedRef.ToUpperInvariant()}|{amt:0.00}";
                if (existingReconciledKeys.Contains(idempotencyKey))
                {
                    unmatched.Add($"Fila {i + 2}: pago duplicado ya conciliado (cuenta {accNum}, ref {normalizedRef}).");
                    continue;
                }

                var match = reportedPayments.FirstOrDefault(p =>
                    p.PortfolioAccountId == account.Id &&
                    ((!string.IsNullOrWhiteSpace(refNum) && string.Equals(p.ReferenceNumber, refNum, StringComparison.OrdinalIgnoreCase)) ||
                     Math.Abs(p.Amount - amt) <= 0.01m));

                if (match != null)
                {
                    match.ReconciliationStatus = PaymentReconciliationStatus.Reconciled;
                    match.ApprovedByUserId = userId;
                    match.ApprovedAt = DateTime.UtcNow;
                    account.PaidAmount = Math.Round(account.PaidAmount + match.Amount, 2, MidpointRounding.AwayFromZero);
                    if (account.PaidAmount >= account.TotalDebt)
                    {
                        account.Status = PortfolioAccountStatus.Paid;
                        account.LifecycleStatus = CaseLifecycleStatus.Completed;
                    }
                    reportedPayments.Remove(match);
                    existingReconciledKeys.Add(idempotencyKey);
                    reconciledExisting++;
                    totalAmount += match.Amount;
                }
                else
                {
                    seq++;
                    var newPay = new PortfolioAccountPayment
                    {
                        TenantId = tenantId,
                        PortfolioAccountId = account.Id,
                        ReceiptNumber = $"BNK-REC-{DateTime.UtcNow:yyyy}-{seq:00000}",
                        PaymentDate = DateTime.UtcNow,
                        Amount = amt,
                        PaymentMethod = PaymentMethod.Transfer,
                        ReferenceNumber = normalizedRef,
                        ReconciliationStatus = PaymentReconciliationStatus.Reconciled,
                        ApprovedByUserId = userId,
                        ApprovedAt = DateTime.UtcNow,
                        Notes = $"Conciliado automáticamente desde archivo bancario {file.FileName}",
                        CreatedByUserId = userId,
                        Active = true
                    };
                    _context.PortfolioAccountPayments.Add(newPay);
                    account.PaidAmount = Math.Round(account.PaidAmount + amt, 2, MidpointRounding.AwayFromZero);
                    if (account.PaidAmount >= account.TotalDebt)
                    {
                        account.Status = PortfolioAccountStatus.Paid;
                        account.LifecycleStatus = CaseLifecycleStatus.Completed;
                    }
                    existingReconciledKeys.Add(idempotencyKey);
                    createdReconciled++;
                    totalAmount += amt;
                }
            }

            await _context.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            return new BatchReconciliationResultDto
            {
                TotalRows = rows.Count,
                ReconciledExistingCount = reconciledExisting,
                CreatedReconciledCount = createdReconciled,
                UnmatchedCount = unmatched.Count,
                TotalReconciledAmount = totalAmount,
                UnmatchedDetails = unmatched.Take(30).ToList()
            };
        }

        // 4. EXPORTACIÓN DE ARCHIVO DE RETORNO AL BANCO (CSV)
        public async Task<(byte[] Content, string FileName)> ExportBankReturnCsvAsync(int? bankId = null, int? batchId = null, CancellationToken ct = default)
        {
            var tenantId = RequireTenant();
            var q = _context.PortfolioAccounts.AsNoTracking()
                .Include(a => a.PortfolioBatch)
                .Include(a => a.LastDisposition)
                .Include(a => a.AssignedCollector)
                .Where(a => a.TenantId == tenantId && !a.IsDeleted);

            if (bankId.HasValue) q = q.Where(a => a.BankId == bankId.Value);
            if (batchId.HasValue) q = q.Where(a => a.PortfolioBatchId == batchId.Value);

            var data = await q.OrderByDescending(a => a.DaysPastDue).ToListAsync(ct);

            var sb = new StringBuilder();
            sb.AppendLine("Documento,Cliente,Cuenta,Banco,Saldo_Original,Pagado_Conciliado,Saldo_Pendiente,Dias_Mora,Estado_Caso,Ultima_Tipificacion,Fecha_Promesa,Monto_Promesa,Ultima_Gestion,Agente");

            foreach (var a in data)
            {
                string Esc(string? s) => $"\"{(s ?? string.Empty).Replace("\"", "\"\"")}\"";
                var remaining = Math.Max(0m, a.TotalDebt - a.PaidAmount);
                sb.AppendLine(string.Join(",",
                    Esc(a.DocumentNumber),
                    Esc(a.DebtorName),
                    Esc(a.ExternalAccountNumber),
                    Esc(a.PortfolioBatch.SourceEntity),
                    a.TotalDebt.ToString("0.00", CultureInfo.InvariantCulture),
                    a.PaidAmount.ToString("0.00", CultureInfo.InvariantCulture),
                    remaining.ToString("0.00", CultureInfo.InvariantCulture),
                    a.DaysPastDue,
                    Esc(a.Status.ToString()),
                    Esc(a.LastDisposition?.Name ?? "Sin tipificar"),
                    Esc(a.NextPromiseDate?.ToString("yyyy-MM-dd")),
                    (a.NextPromiseAmount ?? 0m).ToString("0.00", CultureInfo.InvariantCulture),
                    Esc(a.LastActionDate?.ToString("yyyy-MM-dd HH:mm")),
                    Esc(a.AssignedCollector?.FullName ?? "Sin asignar")));
            }

            var fileName = $"retorno_banco_{DateTime.UtcNow:yyyyMMdd_HHmm}.csv";
            return (Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray(), fileName);
        }

        // 5. MÓDULO DE CALIDAD (QA / AUDITORÍA DE GESTIONES)
        public async Task<IReadOnlyList<QaActionCandidateDto>> GetQaCandidatesAsync(int take = 40, CancellationToken ct = default)
        {
            var tenantId = RequireTenant();
            var evaluatedIds = await _context.QaEvaluations.AsNoTracking()
                .Where(q => q.TenantId == tenantId && !q.IsDeleted)
                .Select(q => q.PortfolioAccountActionId)
                .ToListAsync(ct);
            var evalSet = evaluatedIds.ToHashSet();

            var actions = await _context.PortfolioAccountActions.AsNoTracking()
                .Include(a => a.CreatedByUser)
                .Include(a => a.PortfolioAccount)
                .Where(a => a.TenantId == tenantId && !a.IsDeleted)
                .OrderByDescending(a => a.ActionDate)
                .Take(Math.Clamp(take, 5, 100))
                .ToListAsync(ct);

            return actions.Select(a => new QaActionCandidateDto
            {
                ActionId = a.Id,
                ActionDate = a.ActionDate,
                AgentUserId = a.CreatedByUserId,
                AgentName = a.CreatedByUser.FullName,
                DebtorName = a.PortfolioAccount.DebtorName,
                ExternalAccountNumber = a.PortfolioAccount.ExternalAccountNumber,
                Channel = a.Channel,
                PhoneUsed = a.PhoneUsed,
                CallDurationSeconds = a.CallDurationSeconds,
                RecordingUrl = a.RecordingUrl,
                Notes = a.Notes,
                AlreadyEvaluated = evalSet.Contains(a.Id)
            }).ToList();
        }

        public async Task<IReadOnlyList<QaEvaluationDto>> GetQaEvaluationsAsync(int? agentUserId = null, CancellationToken ct = default)
        {
            var tenantId = RequireTenant();
            var q = _context.QaEvaluations.AsNoTracking()
                .Include(e => e.AgentUser)
                .Include(e => e.EvaluatorUser)
                .Where(e => e.TenantId == tenantId && !e.IsDeleted);
            if (agentUserId.HasValue) q = q.Where(e => e.AgentUserId == agentUserId.Value);

            return await q.OrderByDescending(e => e.EvaluatedAt).Take(100)
                .Select(e => new QaEvaluationDto
                {
                    Id = e.Id, PortfolioAccountActionId = e.PortfolioAccountActionId,
                    AgentUserId = e.AgentUserId, AgentName = e.AgentUser.FullName,
                    EvaluatorName = e.EvaluatorUser.FullName,
                    GreetingScore = e.GreetingScore, VerificationScore = e.VerificationScore,
                    ObjectionHandlingScore = e.ObjectionHandlingScore, DispositionAccuracyScore = e.DispositionAccuracyScore,
                    TotalScore = e.TotalScore, Passed = e.Passed, Feedback = e.Feedback, EvaluatedAt = e.EvaluatedAt
                }).ToListAsync(ct);
        }

        public async Task<QaEvaluationDto> CreateQaEvaluationAsync(CreateQaEvaluationRequestDto request, CancellationToken ct = default)
        {
            var tenantId = RequireTenant();
            var evaluatorId = RequireUser();
            var action = await _context.PortfolioAccountActions.Include(a => a.CreatedByUser)
                .FirstOrDefaultAsync(a => a.Id == request.PortfolioAccountActionId && a.TenantId == tenantId && !a.IsDeleted, ct)
                ?? throw new BusinessException("QA_404", "Gestión no encontrada para evaluar.", HttpStatusCode.NotFound);

            var g = Math.Clamp(request.GreetingScore, 0, 25);
            var v = Math.Clamp(request.VerificationScore, 0, 25);
            var o = Math.Clamp(request.ObjectionHandlingScore, 0, 25);
            var d = Math.Clamp(request.DispositionAccuracyScore, 0, 25);
            var total = g + v + o + d;

            var eval = new QaEvaluation
            {
                TenantId = tenantId,
                PortfolioAccountActionId = action.Id,
                AgentUserId = action.CreatedByUserId,
                EvaluatorUserId = evaluatorId,
                GreetingScore = g, VerificationScore = v, ObjectionHandlingScore = o, DispositionAccuracyScore = d,
                TotalScore = total, Passed = total >= 80, Feedback = request.Feedback?.Trim(),
                EvaluatedAt = DateTime.UtcNow, Active = true
            };
            _context.QaEvaluations.Add(eval);
            await _context.SaveChangesAsync(ct);

            return new QaEvaluationDto
            {
                Id = eval.Id, PortfolioAccountActionId = eval.PortfolioAccountActionId,
                AgentUserId = eval.AgentUserId, AgentName = action.CreatedByUser.FullName,
                EvaluatorName = _currentUser.Username,
                GreetingScore = g, VerificationScore = v, ObjectionHandlingScore = o, DispositionAccuracyScore = d,
                TotalScore = total, Passed = eval.Passed, Feedback = eval.Feedback, EvaluatedAt = eval.EvaluatedAt
            };
        }

        // 6. MOTOR DE COMISIONES Y BONOS (ESTRICTAMENTE SOBRE PAGOS CONCILIADOS)
        public async Task<IReadOnlyList<CommissionRuleDto>> GetCommissionRulesAsync(CancellationToken ct = default)
        {
            var tenantId = RequireTenant();
            return await _context.CommissionRules.AsNoTracking()
                .Where(r => r.TenantId == tenantId && !r.IsDeleted)
                .OrderBy(r => r.MinDaysPastDue)
                .Select(r => new CommissionRuleDto
                {
                    Id = r.Id, Name = r.Name, MinDaysPastDue = r.MinDaysPastDue, MaxDaysPastDue = r.MaxDaysPastDue,
                    RecoveryCommissionPercentage = r.RecoveryCommissionPercentage, CardActivationBonus = r.CardActivationBonus,
                    Currency = r.Currency, Active = r.Active
                }).ToListAsync(ct);
        }

        public async Task<CommissionRuleDto> CreateCommissionRuleAsync(UpsertCommissionRuleRequestDto request, CancellationToken ct = default)
        {
            var tenantId = RequireTenant();
            var entity = new CommissionRule
            {
                TenantId = tenantId, Name = request.Name.Trim(),
                MinDaysPastDue = request.MinDaysPastDue, MaxDaysPastDue = request.MaxDaysPastDue,
                RecoveryCommissionPercentage = request.RecoveryCommissionPercentage,
                CardActivationBonus = request.CardActivationBonus,
                Currency = request.Currency.Trim().ToUpperInvariant(), Active = true
            };
            _context.CommissionRules.Add(entity);
            await _context.SaveChangesAsync(ct);
            return new CommissionRuleDto
            {
                Id = entity.Id, Name = entity.Name, MinDaysPastDue = entity.MinDaysPastDue, MaxDaysPastDue = entity.MaxDaysPastDue,
                RecoveryCommissionPercentage = entity.RecoveryCommissionPercentage, CardActivationBonus = entity.CardActivationBonus,
                Currency = entity.Currency, Active = entity.Active
            };
        }

        public async Task DeleteCommissionRuleAsync(int id, CancellationToken ct = default)
        {
            var tenantId = RequireTenant();
            var entity = await _context.CommissionRules.FirstOrDefaultAsync(r => r.Id == id && r.TenantId == tenantId && !r.IsDeleted, ct)
                ?? throw new BusinessException("COMM_404", "Regla de comisión no encontrada.", HttpStatusCode.NotFound);
            entity.IsDeleted = true;
            await _context.SaveChangesAsync(ct);
        }

        public async Task<IReadOnlyList<AgentCommissionSummaryDto>> CalculateCommissionsAsync(DateTime? from = null, DateTime? to = null, CancellationToken ct = default)
        {
            var tenantId = RequireTenant();
            var start = from ?? new DateTime(DateTime.UtcNow.Year, DateTime.UtcNow.Month, 1, 0, 0, 0, DateTimeKind.Utc);
            var end = to ?? DateTime.UtcNow.Date.AddDays(1);

            var rules = await _context.CommissionRules.AsNoTracking()
                .Where(r => r.TenantId == tenantId && !r.IsDeleted && r.Active)
                .OrderBy(r => r.MinDaysPastDue).ToListAsync(ct);

            var agents = await _context.Users.AsNoTracking()
                .Where(u => u.TenantId == tenantId && !u.IsDeleted && u.Active && u.Role.Name == AppRoles.Collector)
                .Select(u => new { u.Id, u.FullName }).ToListAsync(ct);

            var reconciledPayments = await _context.PortfolioAccountPayments.AsNoTracking()
                .Where(p => p.TenantId == tenantId && !p.IsDeleted && !p.IsReversed &&
                            p.ReconciliationStatus == PaymentReconciliationStatus.Reconciled &&
                            p.PaymentDate >= start && p.PaymentDate < end &&
                            p.PortfolioAccount.AssignedCollectorId != null)
                .Select(p => new { AgentId = p.PortfolioAccount.AssignedCollectorId!.Value, p.Amount, p.PortfolioAccount.DaysPastDue })
                .ToListAsync(ct);

            var activatedCards = await _context.CardLeads.AsNoTracking()
                .Where(l => l.TenantId == tenantId && !l.IsDeleted &&
                            l.Stage == CardLeadStage.DeliveredActivated &&
                            l.AssignedAgentId != null &&
                            (l.ClosedAt ?? l.CreationDate) >= start && (l.ClosedAt ?? l.CreationDate) < end)
                .GroupBy(l => l.AssignedAgentId!.Value)
                .Select(g => new { AgentId = g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.AgentId, x => x.Count, ct);

            var defaultCardBonus = rules.FirstOrDefault(r => r.CardActivationBonus > 0)?.CardActivationBonus ?? 750m;
            var tenantCurrency = await _context.SystemSettings.AsNoTracking()
                .Where(s => s.TenantId == tenantId && !s.IsDeleted && s.Key == "DefaultCurrency")
                .Select(s => s.Value)
                .FirstOrDefaultAsync(ct);
            var effectiveCurrency = string.IsNullOrWhiteSpace(tenantCurrency) ? "DOP" : tenantCurrency.Trim().ToUpperInvariant();

            return agents.Select(ag =>
            {
                var agPayments = reconciledPayments.Where(p => p.AgentId == ag.Id).ToList();
                decimal recComm = 0m;
                foreach (var p in agPayments)
                {
                    var rule = rules.FirstOrDefault(r => p.DaysPastDue >= r.MinDaysPastDue && p.DaysPastDue <= r.MaxDaysPastDue);
                    var pct = rule?.RecoveryCommissionPercentage ?? 2.0m;
                    recComm += Math.Round(p.Amount * (pct / 100m), 2, MidpointRounding.AwayFromZero);
                }

                var cardsCount = activatedCards.TryGetValue(ag.Id, out var c) ? c : 0;
                var cardBonus = cardsCount * defaultCardBonus;
                var recTotal = agPayments.Sum(p => p.Amount);

                return new AgentCommissionSummaryDto
                {
                    AgentId = ag.Id, AgentName = ag.FullName,
                    ReconciledRecoveryAmount = recTotal,
                    RecoveryCommissionAmount = recComm,
                    ValidatedCardsActivated = cardsCount,
                    CardBonusAmount = cardBonus,
                    TotalPayout = recComm + cardBonus,
                    Currency = effectiveCurrency
                };
            }).OrderByDescending(x => x.TotalPayout).ToList();
        }

        // 7. WEBHOOK DE TELEFONÍA (Asterisk / FreePBX / Twilio / Issabel)
        public async Task<bool> ProcessTelephonyWebhookAsync(TelephonyWebhookRequestDto request, CancellationToken ct = default)
        {
            _context.AllowCrossTenantOperations = true;
            PortfolioAccountAction? action = null;
            if (request.ActionId.HasValue)
            {
                action = await _context.PortfolioAccountActions.IgnoreQueryFilters()
                    .FirstOrDefaultAsync(a => a.Id == request.ActionId.Value && !a.IsDeleted, ct);
            }
            else if (!string.IsNullOrWhiteSpace(request.ExternalAccountNumber))
            {
                var acc = request.ExternalAccountNumber.Trim();
                action = await _context.PortfolioAccountActions.IgnoreQueryFilters()
                    .Include(a => a.PortfolioAccount)
                    .Where(a => !a.IsDeleted && a.PortfolioAccount.ExternalAccountNumber == acc)
                    .OrderByDescending(a => a.ActionDate)
                    .FirstOrDefaultAsync(ct);
            }

            if (action == null) return false;
            action.CallDurationSeconds = request.DurationSeconds;
            action.RecordingUrl = request.RecordingUrl?.Trim();
            action.ExternalCallId = request.ExternalCallId?.Trim();
            await _context.SaveChangesAsync(ct);
            return true;
        }

        // 8. PORTAL DE AUTOPAGO PARA EL DEUDOR
        public async Task<PortalLinkResponseDto> GenerateDebtorPortalLinkAsync(int accountId, CancellationToken ct = default)
        {
            var tenantId = RequireTenant();
            var userId = RequireUser();
            var account = await _context.PortfolioAccounts
                .FirstOrDefaultAsync(a => a.Id == accountId && a.TenantId == tenantId && !a.IsDeleted, ct)
                ?? throw new BusinessException("PORT_404", "Cuenta no encontrada.", HttpStatusCode.NotFound);

            if (IsCollector() && account.AssignedCollectorId != userId)
                throw new BusinessException("AUTH_FORBIDDEN", "Esta cuenta no está asignada a tu usuario.", HttpStatusCode.Forbidden);

            var token = Convert.ToHexString(RandomNumberGenerator.GetBytes(20)).ToLowerInvariant();
            var expiresAt = DateTime.UtcNow.AddDays(7);
            _context.DebtorPortalTokens.Add(new DebtorPortalToken
            {
                TenantId = tenantId, Token = token, PortfolioAccountId = account.Id,
                ClientId = account.ClientId, ExpiresAt = expiresAt, CreatedByUserId = userId, Active = true
            });
            await _context.SaveChangesAsync(ct);

            return new PortalLinkResponseDto
            {
                Token = token,
                RelativeUrl = $"/pay/{token}",
                ExpiresAt = expiresAt
            };
        }

        public async Task<PublicDebtorPortalDto> GetPublicPortalAsync(string token, CancellationToken ct = default)
        {
            var portal = await _context.DebtorPortalTokens.AsNoTracking().IgnoreQueryFilters()
                .Include(t => t.PortfolioAccount).ThenInclude(a => a.PortfolioBatch)
                .FirstOrDefaultAsync(t => t.Token == token && !t.IsDeleted, ct)
                ?? throw new BusinessException("PORTAL_404", "Enlace de pago no encontrado o inválido.", HttpStatusCode.NotFound);

            if (portal.IsUsed)
                throw new BusinessException("PORTAL_USED", "Este enlace de pago ya fue utilizado.", HttpStatusCode.Gone);

            if (portal.ExpiresAt < DateTime.UtcNow)
                throw new BusinessException("PORTAL_EXP", "Este enlace de pago ha expirado.", HttpStatusCode.Gone);

            var acc = portal.PortfolioAccount;
            var remaining = Math.Max(0m, acc.TotalDebt - acc.PaidAmount);
            var discountPct = acc.DaysPastDue >= 90 ? 0.15m : acc.DaysPastDue >= 60 ? 0.10m : 0.05m;
            var discountAmt = Math.Round(remaining * discountPct, 2, MidpointRounding.AwayFromZero);

            return new PublicDebtorPortalDto
            {
                MaskedDebtorName = MaskName(acc.DebtorName),
                BankName = acc.PortfolioBatch.SourceEntity,
                MaskedAccountNumber = acc.ExternalAccountNumber.Length > 4
                    ? $"****{acc.ExternalAccountNumber[^4..]}"
                    : acc.ExternalAccountNumber,
                ProductName = acc.ProductName ?? "Producto Bancario",
                Currency = acc.PortfolioBatch.Currency,
                RemainingBalance = remaining,
                SuggestedDiscountAmount = discountAmt,
                SinglePaymentOfferAmount = Math.Max(0m, remaining - discountAmt),
                DaysPastDue = acc.DaysPastDue,
                ExpiresAt = portal.ExpiresAt
            };
        }

        public async Task<string> SubmitPublicPortalPaymentAsync(string token, PublicPortalSubmitPaymentDto request, CancellationToken ct = default)
        {
            if (request.Amount <= 0 || string.IsNullOrWhiteSpace(request.ReferenceNumber))
                throw new BusinessException("PORTAL_PAY_001", "Monto positivo y número de referencia son obligatorios.", HttpStatusCode.BadRequest);

            if (!string.IsNullOrWhiteSpace(request.EvidenceDataBase64))
            {
                const int maxEvidenceBytes = 5 * 1024 * 1024;
                if (request.EvidenceDataBase64.Length > (maxEvidenceBytes * 4 / 3) + 128)
                    throw new BusinessException("PORTAL_PAY_SIZE", "El comprobante excede el tamaño máximo permitido (5 MB).", HttpStatusCode.BadRequest);

                var allowedTypes = new[] { "image/jpeg", "image/png", "image/webp", "application/pdf" };
                var contentType = (request.EvidenceContentType ?? string.Empty).Trim().ToLowerInvariant();
                if (!string.IsNullOrWhiteSpace(contentType) && !allowedTypes.Contains(contentType))
                    throw new BusinessException("PORTAL_PAY_MIME", "Tipo de archivo no permitido. Usa JPG, PNG, WEBP o PDF.", HttpStatusCode.BadRequest);
            }

            _context.AllowCrossTenantOperations = true;
            var portal = await _context.DebtorPortalTokens.IgnoreQueryFilters()
                .Include(t => t.PortfolioAccount)
                .FirstOrDefaultAsync(t => t.Token == token && !t.IsDeleted, ct)
                ?? throw new BusinessException("PORTAL_404", "Enlace de pago no encontrado.", HttpStatusCode.NotFound);

            if (portal.IsUsed)
                throw new BusinessException("PORTAL_USED", "Este enlace de pago ya fue utilizado.", HttpStatusCode.Gone);

            if (portal.ExpiresAt < DateTime.UtcNow)
                throw new BusinessException("PORTAL_EXP", "Este enlace de pago ha expirado.", HttpStatusCode.Gone);

            var seq = await _context.PortfolioAccountPayments.IgnoreQueryFilters().CountAsync(p => p.TenantId == portal.TenantId, ct) + 1;
            var receipt = $"SELF-PAG-{DateTime.UtcNow:yyyy}-{seq:00000}";

            _context.PortfolioAccountPayments.Add(new PortfolioAccountPayment
            {
                TenantId = portal.TenantId,
                PortfolioAccountId = portal.PortfolioAccountId,
                ReceiptNumber = receipt,
                PaymentDate = DateTime.UtcNow,
                Amount = Math.Round(request.Amount, 2, MidpointRounding.AwayFromZero),
                PaymentMethod = request.PaymentMethod,
                ReferenceNumber = request.ReferenceNumber.Trim(),
                EvidenceFileName = request.EvidenceFileName?.Trim(),
                EvidenceContentType = request.EvidenceContentType?.Trim(),
                EvidenceDataBase64 = request.EvidenceDataBase64,
                Notes = $"Autopago enviado por deudor vía Portal. {request.Notes}".Trim(),
                ReconciliationStatus = PaymentReconciliationStatus.Reported,
                CreatedByUserId = portal.CreatedByUserId,
                Active = true
            });

            portal.IsUsed = true;
            portal.UsedAt = DateTime.UtcNow;

            _context.PortfolioAuditLogs.Add(new PortfolioAuditLog
            {
                TenantId = portal.TenantId,
                PortfolioAccountId = portal.PortfolioAccountId,
                EntityType = "DebtorPortalPayment",
                ActionType = "SelfServicePaymentReported",
                NewValue = $"{receipt} ({request.Amount:N2})",
                Reason = $"Comprobante enviado por deudor (Ref: {request.ReferenceNumber.Trim()})",
                PerformedBy = "debtor-portal",
                PerformedAt = DateTime.UtcNow
            });

            await _context.SaveChangesAsync(ct);
            return receipt;
        }

        // Helpers
        private static string MaskName(string fullName)
        {
            var parts = fullName.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            return string.Join(" ", parts.Select(p => p.Length <= 2 ? p : $"{p[0]}***{p[^1]}"));
        }

        private static async Task<List<Dictionary<string, string>>> ParseFlatRowsAsync(IFormFile file, CancellationToken ct)
        {
            var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (ext is ".xlsx" or ".xls")
            {
                using var stream = file.OpenReadStream();
                using var wb = new XLWorkbook(stream);
                var ws = wb.Worksheets.First();
                var headers = ws.FirstRowUsed()!.Cells().Select(c => Norm(c.GetString())).ToArray();
                return ws.RowsUsed().Skip(1).Select(row => headers.Select((h, i) => new { h, v = row.Cell(i + 1).GetString().Trim() }).ToDictionary(x => x.h, x => x.v)).ToList();
            }

            using var reader = new StreamReader(file.OpenReadStream(), Encoding.UTF8, true);
            var text = await reader.ReadToEndAsync(ct);
            var lines = text.Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries);
            if (lines.Length < 2) return new();
            var delim = new[] { ',', ';', '|', '\t' }.OrderByDescending(d => lines[0].Count(c => c == d)).First();
            var cols = lines[0].Split(delim).Select(Norm).ToArray();
            return lines.Skip(1).Select(line => cols.Zip(line.Split(delim), (h, v) => new { h, v = v.Trim().Trim('"') }).ToDictionary(x => x.h, x => x.v)).ToList();
        }

        private static string Pick(Dictionary<string, string> row, params string[] keys)
            => keys.Select(Norm).Select(k => row.TryGetValue(k, out var v) ? v : string.Empty).FirstOrDefault(v => !string.IsNullOrWhiteSpace(v)) ?? string.Empty;

        private static string Norm(string s) => s.Trim().ToLowerInvariant().Replace("á", "a").Replace("é", "e").Replace("í", "i").Replace("ó", "o").Replace("ú", "u").Replace(" ", "").Replace("_", "");
    }
}
