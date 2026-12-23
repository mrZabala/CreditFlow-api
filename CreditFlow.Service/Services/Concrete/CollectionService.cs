using AutoMapper;
using CreditFlow.BussinesLogic.Dtos.Collections;
using CreditFlow.BussinesLogic.Services.Abstract;
using CreditFlow.Common.Enums;
using CreditFlow.Common.Exceptions;
using CreditFlow.Common.Constants;
using CreditFlow.Common.Services;
using CreditFlow.DataAccess.Repositories.Abstract;
using CreditFlow.Domain.Entities;
using Microsoft.Extensions.Logging;
using System.Net;

namespace CreditFlow.BussinesLogic.Services.Concrete
{
    public class CollectionService : ICollectionService
    {
        private readonly ICollectionActionRepository _collectionRepository;
        private readonly ILoanRepository _loanRepository;
        private readonly IMapper _mapper;
        private readonly ILogger<CollectionService> _logger;
        private readonly ICurrentUserService _currentUserService;
        private readonly IAttendanceService _attendanceService;

        public CollectionService(
            ICollectionActionRepository collectionRepository,
            ILoanRepository loanRepository,
            IMapper mapper,
            ILogger<CollectionService> logger,
            ICurrentUserService currentUserService,
            IAttendanceService attendanceService)
        {
            _collectionRepository = collectionRepository;
            _loanRepository = loanRepository;
            _mapper = mapper;
            _logger = logger;
            _currentUserService = currentUserService;
            _attendanceService = attendanceService;
        }

        public async Task<CollectionActionResponseDto> CreateAsync(CreateCollectionActionDto request, string currentUser, CancellationToken cancellationToken = default)
        {
            await _attendanceService.EnsureCollectorOperationalAsync(cancellationToken);
            var loan = await _loanRepository.GetByIdAsync(request.LoanId, cancellationToken);
            if (loan == null)
                throw new BusinessException("LOAN_001", "No se encontró el préstamo.", HttpStatusCode.NotFound);
            if (loan.RemainingBalance <= 0)
                throw new BusinessException("LOAN_003", "No se pueden registrar gestiones para un préstamo pagado.", HttpStatusCode.BadRequest);

            if (request.Outcome == CollectionOutcome.PromiseToPay)
            {
                if (!request.PromiseDate.HasValue || request.PromiseDate.Value <= DateTime.UtcNow)
                    throw new BusinessException("COLL_001", "La fecha de promesa debe ser futura.", HttpStatusCode.BadRequest);
                if (!request.PromisedAmount.HasValue || request.PromisedAmount.Value <= 0)
                    throw new BusinessException("COLL_002", "El monto prometido debe ser mayor que cero.", HttpStatusCode.BadRequest);
            }

            var action = _mapper.Map<CollectionAction>(request);
            action.ActionDate = request.ActionDate == default ? DateTime.UtcNow : request.ActionDate;
            action.CreateBy = currentUser;
            await _collectionRepository.AddAsync(action, cancellationToken);
            await _collectionRepository.SaveChangesAsync(cancellationToken);

            _logger.LogInformation("Gestión de cobranza registrada para préstamo {LoanId} por {User}.", request.LoanId, currentUser);
            return _mapper.Map<CollectionActionResponseDto>(action);
        }

        public async Task<CollectionActionResponseDto> GetByIdAsync(int id, CancellationToken cancellationToken = default)
        {
            var action = await _collectionRepository.GetByIdAsync(id, cancellationToken);
            if (action == null)
                throw new BusinessException("COLL_003", $"No se encontró la gestión de cobranza con ID {id}.", HttpStatusCode.NotFound);
            if (_currentUserService.Role == AppRoles.Collector && !string.Equals(action.CreateBy, _currentUserService.Username, StringComparison.OrdinalIgnoreCase))
                throw new BusinessException("AUTH_FORBIDDEN", "No tienes permisos para ver gestiones de otro gestor.", HttpStatusCode.Forbidden);

            return _mapper.Map<CollectionActionResponseDto>(action);
        }

        public Task<IReadOnlyList<CollectionActionResponseDto>> GetByLoanAsync(int loanId, CancellationToken cancellationToken = default)
            => GetByLoanIdAsync(loanId, cancellationToken);

        public async Task<IReadOnlyList<CollectionActionResponseDto>> GetByLoanIdAsync(int loanId, CancellationToken cancellationToken = default)
        {
            var actions = await _collectionRepository.GetByLoanIdAsync(loanId, cancellationToken);
            if (_currentUserService.Role == AppRoles.Collector)
                actions = actions.Where(x => string.Equals(x.CreateBy, _currentUserService.Username, StringComparison.OrdinalIgnoreCase)).ToList();
            return _mapper.Map<IReadOnlyList<CollectionActionResponseDto>>(actions);
        }

        public async Task<IReadOnlyList<CollectionActionResponseDto>> GetOverduePromisesAsync(CancellationToken cancellationToken = default)
        {
            var actions = await _collectionRepository.GetPendingPromisesAsync(DateTime.UtcNow, cancellationToken);
            if (_currentUserService.Role == AppRoles.Collector)
                actions = actions.Where(x => string.Equals(x.CreateBy, _currentUserService.Username, StringComparison.OrdinalIgnoreCase)).ToList();
            return _mapper.Map<IReadOnlyList<CollectionActionResponseDto>>(actions);
        }
    }
}
