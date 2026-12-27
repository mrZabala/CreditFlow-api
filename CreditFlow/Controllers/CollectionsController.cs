using CreditFlow.BussinesLogic.Dtos.Collections;
using CreditFlow.BussinesLogic.Services.Abstract;
using CreditFlow.Common.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace CreditFlow.Controllers
{
    [ApiController]
    [Route("api/collections")]
    [Authorize(Policy = SecurityPolicies.CanManageCollections)]
    public class CollectionsController : ControllerBase
    {
        private readonly ICollectionService _collectionService;

        public CollectionsController(ICollectionService collectionService) => _collectionService = collectionService;

        [HttpGet("loan/{loanId:int}")]
        public Task<IReadOnlyList<CollectionActionResponseDto>> GetByLoan(int loanId, CancellationToken cancellationToken)
            => _collectionService.GetByLoanIdAsync(loanId, cancellationToken);

        [HttpGet("overdue-promises")]
        public Task<IReadOnlyList<CollectionActionResponseDto>> GetOverduePromises(CancellationToken cancellationToken)
            => _collectionService.GetOverduePromisesAsync(cancellationToken);

        [HttpPost]
        [Authorize(Policy = SecurityPolicies.CanManageCollections)]
        public Task<CollectionActionResponseDto> Create(CreateCollectionActionDto request, CancellationToken cancellationToken)
            => _collectionService.CreateAsync(request, CurrentUser(), cancellationToken);

        private string CurrentUser() => User.FindFirstValue(ClaimTypes.Name) ?? User.Identity?.Name ?? "SYSTEM";
    }
}
