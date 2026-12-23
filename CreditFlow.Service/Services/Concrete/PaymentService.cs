using AutoMapper;
using CreditFlow.BussinesLogic.Dtos.Payments;
using CreditFlow.BussinesLogic.Services.Abstract;
using CreditFlow.Common.Enums;
using CreditFlow.Common.Exceptions;
using CreditFlow.Common.Helpers;
using CreditFlow.Common.Models;
using CreditFlow.DataAccess;
using CreditFlow.DataAccess.Repositories.Abstract;
using CreditFlow.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Net;

namespace CreditFlow.BussinesLogic.Services.Concrete
{
    public class PaymentService : IPaymentService
    {
        private readonly IPaymentRepository _paymentRepository;
        private readonly ILoanRepository _loanRepository;
        private readonly CreditFlowDbContext _context;
        private readonly IMapper _mapper;
        private readonly ILogger<PaymentService> _logger;
        private readonly IAttendanceService _attendanceService;

        public PaymentService(
            IPaymentRepository paymentRepository,
            ILoanRepository loanRepository,
            CreditFlowDbContext context,
            IMapper mapper,
            ILogger<PaymentService> logger,
            IAttendanceService attendanceService)
        {
            _paymentRepository = paymentRepository;
            _loanRepository = loanRepository;
            _context = context;
            _mapper = mapper;
            _logger = logger;
            _attendanceService = attendanceService;
        }

        public async Task<PaymentResponseDto> RegisterPaymentAsync(CreatePaymentDto request, string currentUser, CancellationToken cancellationToken = default)
        {
            await _attendanceService.EnsureCollectorOperationalAsync(cancellationToken);
            if (!string.IsNullOrWhiteSpace(request.IdempotencyKey))
            {
                var existingPayment = await _paymentRepository.GetByIdempotencyKeyAsync(request.IdempotencyKey, cancellationToken);
                if (existingPayment != null)
                    return _mapper.Map<PaymentResponseDto>(existingPayment);
            }

            var amount = request.Amount > 0 ? request.Amount : request.TotalPaid;
            if (amount <= 0)
                throw new BusinessException("PAY_001", "El monto del pago debe ser mayor que cero.", HttpStatusCode.BadRequest);

            var loan = await _loanRepository.GetByIdWithDetailsAsync(request.LoanId, cancellationToken);
            if (loan == null)
                throw new BusinessException("LOAN_001", "No se encontró el préstamo.", HttpStatusCode.NotFound);
            if (loan.RemainingBalance <= 0 || loan.Status == LoanStatus.Paid)
                throw new BusinessException("LOAN_003", "El préstamo ya está pagado.", HttpStatusCode.BadRequest);

            var installments = loan.Installments
                .Where(x => !x.IsDeleted && x.Status != InstallmentStatus.Paid)
                .OrderBy(x => x.InstallmentNumber)
                .ToList();
            var installmentIds = installments.Select(x => x.Id).ToList();
            var previousAllocations = await _context.PaymentAllocations
                .AsNoTracking()
                .Where(x => !x.IsDeleted && installmentIds.Contains(x.InstallmentId)
                    && !_context.Payments.Any(p => p.Id == x.PaymentId && p.IsReversed))
                .ToListAsync(cancellationToken);

            await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);
            try
            {
                var payment = new Payment
                {
                    ReceiptNumber = NumberGenerator.FormatPaymentNumber(await _paymentRepository.GetNextSequenceNumberAsync(cancellationToken)),
                    LoanId = loan.Id,
                    PaymentDate = request.PaymentDate == default ? DateTime.UtcNow : request.PaymentDate,
                    TotalPaid = CalculationHelper.RoundCurrency(amount),
                    PaymentMethod = request.PaymentMethod,
                    ReferenceNumber = request.ReferenceNumber,
                    IdempotencyKey = string.IsNullOrWhiteSpace(request.IdempotencyKey) ? null : request.IdempotencyKey.Trim(),
                    Active = true,
                    CreateBy = currentUser,
                    Allocations = new List<PaymentAllocation>()
                };

                var available = CalculationHelper.RoundCurrency(amount);
                var principalApplied = 0m;
                foreach (var installment in installments)
                {
                    var allocations = previousAllocations.Where(x => x.InstallmentId == installment.Id);
                    var paidLateFee = allocations.Sum(x => x.AppliedToLateFee);
                    var paidInterest = allocations.Sum(x => x.AppliedToInterest);
                    var paidPrincipal = allocations.Sum(x => x.AppliedToPrincipal);
                    var lateFeePending = Math.Max(0, CalculationHelper.RoundCurrency(installment.LateFeeAmount - paidLateFee));
                    var interestPending = Math.Max(0, CalculationHelper.RoundCurrency(installment.InterestAmount - paidInterest));
                    var principalPending = Math.Max(0, CalculationHelper.RoundCurrency(installment.PrincipalAmount - paidPrincipal));

                    var toLateFee = Math.Min(available, lateFeePending);
                    available = CalculationHelper.RoundCurrency(available - toLateFee);
                    var toInterest = Math.Min(available, interestPending);
                    available = CalculationHelper.RoundCurrency(available - toInterest);
                    var toPrincipal = Math.Min(available, principalPending);
                    available = CalculationHelper.RoundCurrency(available - toPrincipal);
                    var applied = toLateFee + toInterest + toPrincipal;
                    if (applied <= 0) continue;

                    installment.AmountPaid = CalculationHelper.RoundCurrency(installment.AmountPaid + applied);
                    var installmentTotal = CalculationHelper.RoundCurrency(installment.TotalDue);
                    installment.Status = installment.AmountPaid >= installmentTotal ? InstallmentStatus.Paid : InstallmentStatus.PartiallyPaid;
                    if (installment.Status == InstallmentStatus.Paid)
                        installment.PaidDate = payment.PaymentDate;

                    payment.Allocations.Add(new PaymentAllocation
                    {
                        Installment = installment,
                        AppliedToLateFee = toLateFee,
                        AppliedToInterest = toInterest,
                        AppliedToPrincipal = toPrincipal,
                        Active = true,
                        CreateBy = currentUser
                    });
                    principalApplied = CalculationHelper.RoundCurrency(principalApplied + toPrincipal);
                    if (available <= 0) break;
                }

                if (available > 0)
                    throw new BusinessException("PAY_003", "El monto excede el saldo pendiente del préstamo.", HttpStatusCode.BadRequest);

                loan.RemainingBalance = Math.Max(0, CalculationHelper.RoundCurrency(loan.RemainingBalance - principalApplied));
                loan.Status = loan.RemainingBalance <= 0 ? LoanStatus.Paid : LoanStatus.Current;
                _context.Payments.Add(payment);
                await _context.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);

                _logger.LogInformation("Pago {ReceiptNumber} registrado para préstamo {LoanId} por {User}.", payment.ReceiptNumber, loan.Id, currentUser);
                return _mapper.Map<PaymentResponseDto>(payment);
            }
            catch
            {
                await transaction.RollbackAsync(cancellationToken);
                throw;
            }
        }

        public async Task<PaymentResponseDto> GetByIdAsync(int id, CancellationToken cancellationToken = default)
        {
            var payment = await _paymentRepository.GetByIdWithAllocationsAsync(id, cancellationToken);
            if (payment == null)
                throw new BusinessException("PAY_004", $"No se encontró el pago con ID {id}.", HttpStatusCode.NotFound);
            return _mapper.Map<PaymentResponseDto>(payment);
        }

        public async Task<IReadOnlyList<PaymentResponseDto>> GetByLoanIdAsync(int loanId, CancellationToken cancellationToken = default)
        {
            var payments = await _paymentRepository.GetByLoanIdAsync(loanId, cancellationToken);
            return _mapper.Map<IReadOnlyList<PaymentResponseDto>>(payments);
        }

        public async Task<PagedResponseDto<PaymentResponseDto>> GetPagedAsync(PagedRequestDto request, CancellationToken cancellationToken = default)
        {
            var result = await _paymentRepository.GetPagedAsync(request, cancellationToken);
            return new PagedResponseDto<PaymentResponseDto>
            {
                Items = _mapper.Map<IReadOnlyList<PaymentResponseDto>>(result.Items),
                PageNumber = request.PageNumber,
                PageSize = request.PageSize,
                TotalCount = result.TotalCount
            };
        }

        public async Task<PaymentResponseDto> ReverseAsync(int id, string reason, string currentUser, CancellationToken cancellationToken = default)
        {
            var payment = await _paymentRepository.GetByIdWithAllocationsAsync(id, cancellationToken);
            if (payment == null)
                throw new BusinessException("PAY_004", $"No se encontró el pago con ID {id}.", HttpStatusCode.NotFound);
            if (payment.IsReversed)
                throw new BusinessException("PAY_005", "El pago ya fue anulado.", HttpStatusCode.Conflict);

            await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);
            try
            {
                var principalRestored = 0m;
                foreach (var allocation in payment.Allocations.Where(x => !x.IsDeleted))
                {
                    var installment = allocation.Installment;
                    installment.AmountPaid = Math.Max(0, CalculationHelper.RoundCurrency(
                        installment.AmountPaid - allocation.AppliedToLateFee - allocation.AppliedToInterest - allocation.AppliedToPrincipal));
                    installment.Status = installment.AmountPaid <= 0
                        ? InstallmentStatus.Pending
                        : installment.AmountPaid >= installment.TotalDue
                            ? InstallmentStatus.Paid
                            : InstallmentStatus.PartiallyPaid;
                    if (installment.Status != InstallmentStatus.Paid)
                        installment.PaidDate = null;
                    principalRestored = CalculationHelper.RoundCurrency(principalRestored + allocation.AppliedToPrincipal);
                }

                if (payment.Loan != null)
                {
                    payment.Loan.RemainingBalance = Math.Min(
                        payment.Loan.PrincipalAmount,
                        CalculationHelper.RoundCurrency(payment.Loan.RemainingBalance + principalRestored));
                    if (payment.Loan.Status == LoanStatus.Paid)
                        payment.Loan.Status = LoanStatus.Current;
                }

                payment.IsReversed = true;
                payment.ReversedDate = DateTime.UtcNow;
                payment.ReversalReason = string.IsNullOrWhiteSpace(reason) ? "Anulación solicitada por el usuario." : reason.Trim();
                payment.ModifiedBy = currentUser;
                await _context.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);

                _logger.LogWarning("Pago {PaymentId} anulado por {User}.", id, currentUser);
                return _mapper.Map<PaymentResponseDto>(payment);
            }
            catch
            {
                await transaction.RollbackAsync(cancellationToken);
                throw;
            }
        }
    }
}
