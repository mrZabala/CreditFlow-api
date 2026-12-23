using AutoMapper;
using CreditFlow.BussinesLogic.Dtos.Loans;
using CreditFlow.BussinesLogic.Services.Abstract;
using CreditFlow.Common.Enums;
using CreditFlow.Common.Exceptions;
using CreditFlow.Common.Helpers;
using CreditFlow.Common.Constants;
using CreditFlow.Common.Services;
using CreditFlow.Common.Models;
using CreditFlow.DataAccess;
using CreditFlow.DataAccess.Repositories.Abstract;
using CreditFlow.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Globalization;
using System.Net;

namespace CreditFlow.BussinesLogic.Services.Concrete
{
    public class LoanService : ILoanService
    {
        private readonly ILoanRepository _loanRepository;
        private readonly IClienteRepository _clientRepository;
        private readonly ILoanProductRepository _loanProductRepository;
        private readonly CreditFlowDbContext _context;
        private readonly IMapper _mapper;
        private readonly ILogger<LoanService> _logger;
        private readonly ICurrentUserService _currentUserService;

        public LoanService(
            ILoanRepository loanRepository,
            IClienteRepository clientRepository,
            ILoanProductRepository loanProductRepository,
            CreditFlowDbContext context,
            IMapper mapper,
            ILogger<LoanService> logger,
            ICurrentUserService currentUserService)
        {
            _loanRepository = loanRepository;
            _clientRepository = clientRepository;
            _loanProductRepository = loanProductRepository;
            _context = context;
            _mapper = mapper;
            _logger = logger;
            _currentUserService = currentUserService;
        }

        public async Task<LoanSimulationResponseDto> SimulateAsync(SimulateLoanDto request, CancellationToken cancellationToken = default)
        {
            if (request.PrincipalAmount <= 0)
                throw new BusinessException("LOAN_004", "El monto principal debe ser mayor que cero.", HttpStatusCode.BadRequest);

            var product = await _loanProductRepository.GetByIdAsync(request.LoanProductId, cancellationToken);
            if (product == null || !product.Active)
                throw new BusinessException("PROD_001", "El producto financiero no existe o está inactivo.", HttpStatusCode.NotFound);
            if (request.TermMonths < product.MinTermMonths || request.TermMonths > product.MaxTermMonths)
                throw new BusinessException("PROD_002", $"El plazo debe estar entre {product.MinTermMonths} y {product.MaxTermMonths} meses.", HttpStatusCode.BadRequest);

            var annualRate = request.CustomInterestRate ?? product.DefaultInterestRate;
            var monthlyPayment = CalculationHelper.CalculateFixedInstallment(request.PrincipalAmount, annualRate / 12m, request.TermMonths);
            var remaining = CalculationHelper.RoundCurrency(request.PrincipalAmount);
            var firstDate = (request.StartDate == default ? DateTime.UtcNow.Date : request.StartDate.Date).AddMonths(1);
            var response = new LoanSimulationResponseDto { MonthlyPayment = monthlyPayment };

            for (var number = 1; number <= request.TermMonths; number++)
            {
                var interest = CalculationHelper.RoundCurrency(remaining * (annualRate / 12m / 100m));
                var principal = number == request.TermMonths ? remaining : Math.Min(remaining, CalculationHelper.RoundCurrency(monthlyPayment - interest));
                response.Installments.Add(new LoanSimulationInstallmentDto
                {
                    InstallmentNumber = number,
                    DueDate = firstDate.AddMonths(number - 1),
                    PrincipalAmount = principal,
                    InterestAmount = interest,
                    TotalDue = CalculationHelper.RoundCurrency(principal + interest)
                });
                remaining = CalculationHelper.RoundCurrency(remaining - principal);
            }

            response.TotalInterest = CalculationHelper.RoundCurrency(response.Installments.Sum(x => x.InterestAmount));
            response.TotalToPay = CalculationHelper.RoundCurrency(response.Installments.Sum(x => x.TotalDue));
            return response;
        }

        public async Task<decimal> GetAnalystMaxApprovalAmountAsync(CancellationToken cancellationToken = default)
        {
            const decimal defaultLimit = 200000m;
            var setting = await _context.SystemSettings
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.Key == "AnalystMaxApprovalAmount" && x.Active && !x.IsDeleted, cancellationToken);
            if (setting != null && decimal.TryParse(setting.Value, NumberStyles.Any, CultureInfo.InvariantCulture, out var parsed) && parsed > 0)
                return parsed;
            return defaultLimit;
        }

        public async Task<LoanDetailResponseDto> CreateAsync(CreateLoanDto request, string currentUser, CancellationToken cancellationToken = default)
        {
            if (_currentUserService.Role == AppRoles.Analyst)
            {
                var maxApprovalAmount = await GetAnalystMaxApprovalAmountAsync(cancellationToken);
                if (request.PrincipalAmount > maxApprovalAmount)
                    throw new BusinessException("LOAN_AUTH_001", $"Los analistas solo pueden originar préstamos hasta RD$ {maxApprovalAmount:N2}. Montos superiores requieren aprobación de un Administrador.", HttpStatusCode.Forbidden);
            }

            if (request.PrincipalAmount <= 0)
                throw new BusinessException("LOAN_004", "El monto principal debe ser mayor que cero.", HttpStatusCode.BadRequest);

            var client = await _clientRepository.GetByIdAsync(request.ClientId, cancellationToken);
            if (client == null)
                throw new BusinessException("CLIENT_001", "El cliente no existe.", HttpStatusCode.NotFound);
            if (!client.Active || client.RiskLevel == RiskLevel.Blocked)
                throw new BusinessException("CLIENT_003", "El cliente está inactivo o bloqueado.", HttpStatusCode.BadRequest);

            var product = await _loanProductRepository.GetByIdAsync(request.LoanProductId, cancellationToken);
            if (product == null || !product.Active)
                throw new BusinessException("PROD_001", "El producto financiero no existe o está inactivo.", HttpStatusCode.NotFound);
            if (request.TermMonths < product.MinTermMonths || request.TermMonths > product.MaxTermMonths)
                throw new BusinessException("PROD_002", $"El plazo debe estar entre {product.MinTermMonths} y {product.MaxTermMonths} meses.", HttpStatusCode.BadRequest);

            var clientLoans = await _loanRepository.GetByClientIdAsync(client.Id, cancellationToken);
            var committedBalance = clientLoans
                .Where(x => x.Active && x.Status != LoanStatus.Paid && x.Status != LoanStatus.WrittenOff)
                .Sum(x => x.RemainingBalance);
            if (request.PrincipalAmount > client.CreditLimit - committedBalance)
                throw new BusinessException("CLIENT_004", "El monto excede el crédito disponible del cliente.", HttpStatusCode.BadRequest);

            var startDate = request.StartDate == default ? DateTime.UtcNow.Date : request.StartDate.Date;
            var firstPaymentDate = request.FirstPaymentDate == default ? startDate.AddMonths(1) : request.FirstPaymentDate.Date;
            var annualInterestRate = request.InterestRate ?? product.DefaultInterestRate;
            var monthlyRate = annualInterestRate / 12m;
            var monthlyPayment = CalculationHelper.CalculateFixedInstallment(request.PrincipalAmount, monthlyRate, request.TermMonths);
            var loanNumber = NumberGenerator.FormatLoanNumber(await _loanRepository.GetNextSequenceNumberAsync(cancellationToken));

            var loan = new Loan
            {
                LoanNumber = loanNumber,
                ClientId = client.Id,
                LoanProductId = product.Id,
                PrincipalAmount = CalculationHelper.RoundCurrency(request.PrincipalAmount),
                InterestRate = annualInterestRate,
                LateFeeRate = product.LateFeeRate,
                TermMonths = request.TermMonths,
                DisbursementDate = startDate,
                FirstPaymentDate = firstPaymentDate,
                RemainingBalance = CalculationHelper.RoundCurrency(request.PrincipalAmount),
                Status = LoanStatus.Approved,
                Active = true,
                CreateBy = currentUser,
                Installments = new List<Installment>()
            };

            var remainingPrincipal = loan.PrincipalAmount;
            for (var number = 1; number <= request.TermMonths; number++)
            {
                var interest = CalculationHelper.RoundCurrency(remainingPrincipal * (monthlyRate / 100m));
                var principal = number == request.TermMonths
                    ? remainingPrincipal
                    : CalculationHelper.RoundCurrency(monthlyPayment - interest);
                principal = Math.Min(principal, remainingPrincipal);
                var totalDue = CalculationHelper.RoundCurrency(principal + interest);

                loan.Installments.Add(new Installment
                {
                    InstallmentNumber = number,
                    DueDate = firstPaymentDate.AddMonths(number - 1),
                    PrincipalAmount = principal,
                    InterestAmount = interest,
                    LateFeeAmount = 0,
                    TotalDue = totalDue,
                    AmountPaid = 0,
                    Status = InstallmentStatus.Pending,
                    Active = true,
                    CreateBy = currentUser
                });
                remainingPrincipal = CalculationHelper.RoundCurrency(remainingPrincipal - principal);
            }

            loan.TotalAmount = CalculationHelper.RoundCurrency(loan.Installments.Sum(x => x.TotalDue));

            await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);
            try
            {
                await _loanRepository.AddAsync(loan, cancellationToken);
                await _loanRepository.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);
            }
            catch
            {
                await transaction.RollbackAsync(cancellationToken);
                throw;
            }

            _logger.LogInformation("Préstamo {LoanNumber} creado para cliente {ClientId} por {User}.", loan.LoanNumber, loan.ClientId, currentUser);
            return _mapper.Map<LoanDetailResponseDto>(loan);
        }

        public async Task<LoanDetailResponseDto> GetByIdAsync(int id, CancellationToken cancellationToken = default)
        {
            var loan = await _loanRepository.GetByIdWithDetailsAsync(id, cancellationToken);
            if (loan == null)
                throw new BusinessException("LOAN_001", $"No se encontró el préstamo con ID {id}.", HttpStatusCode.NotFound);
            return _mapper.Map<LoanDetailResponseDto>(loan);
        }

        public async Task<IReadOnlyList<LoanResponseDto>> GetByClientIdAsync(int clientId, CancellationToken cancellationToken = default)
        {
            var loans = await _loanRepository.GetByClientIdAsync(clientId, cancellationToken);
            return _mapper.Map<IReadOnlyList<LoanResponseDto>>(loans);
        }

        public async Task<PagedResponseDto<LoanResponseDto>> GetPagedAsync(PagedRequestDto request, LoanStatus? status = null, int? clientId = null, CancellationToken cancellationToken = default)
        {
            var result = await _loanRepository.GetPagedAsync(request, status, clientId, cancellationToken);
            return new PagedResponseDto<LoanResponseDto>
            {
                Items = _mapper.Map<IReadOnlyList<LoanResponseDto>>(result.Items),
                PageNumber = request.PageNumber,
                PageSize = request.PageSize,
                TotalCount = result.TotalCount
            };
        }

        public async Task<IReadOnlyList<LoanResponseDto>> GetAllAsync(CancellationToken cancellationToken = default)
        {
            var loans = await _loanRepository.GetAllAsync(cancellationToken);
            return _mapper.Map<IReadOnlyList<LoanResponseDto>>(loans);
        }
    }
}
