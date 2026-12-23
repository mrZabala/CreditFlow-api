using AutoMapper;
using CreditFlow.BussinesLogic.Dtos.LoanProducts;
using CreditFlow.BussinesLogic.Services.Abstract;
using CreditFlow.Common.Exceptions;
using CreditFlow.Common.Helpers;
using CreditFlow.Common.Services;
using CreditFlow.DataAccess.Repositories.Abstract;
using CreditFlow.Domain.Entities;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Caching.Memory;
using System.Net;
using System.Linq;

namespace CreditFlow.BussinesLogic.Services.Concrete
{
    public class LoanProductService : ILoanProductService
    {
        private readonly ILoanProductRepository _loanProductRepository;
        private readonly IMapper _mapper;
        private readonly ILogger _logger;
        private readonly IMemoryCache _cache;
        private readonly ICurrentUserService _currentUser;
        public LoanProductService(
            ILoanProductRepository loanProductRepository,
            IMapper mapper,
            ILogger<LoanProductService> logger,
            IMemoryCache cache,
            ICurrentUserService currentUser
        )
        {
            _loanProductRepository = loanProductRepository;
            _mapper = mapper;
            _logger = logger;
            _cache = cache;
            _currentUser = currentUser;
        }
        private string ActiveProductsCacheKey => $"loan-products:active:{_currentUser.TenantId?.ToString() ?? "system"}";
        public async Task<IEnumerable<LoanProductResponseDto>> GetAllAsync(bool onlyActive = true, CancellationToken cancellationToken = default)
        {
            if (onlyActive && _cache.TryGetValue(ActiveProductsCacheKey, out IReadOnlyList<LoanProductResponseDto> cached))
                return cached;

            var allProducts = await _loanProductRepository.GetAllAsync(cancellationToken);

            var filtered = allProducts
                .Where(p => !p.IsDeleted && (!onlyActive || p.Active))
                .OrderBy(p => p.Name);

            var products = _mapper.Map<IEnumerable<LoanProductResponseDto>>(filtered).ToList();

            if (products.Count == 0)
            {
                var message = onlyActive
                    ? "No existen productos de préstamo activos."
                    : "No existen productos de préstamo registrados.";

                throw new BusinessException("PROD_007", message, HttpStatusCode.NotFound);
            }

            if (onlyActive)
                _cache.Set(ActiveProductsCacheKey, products, TimeSpan.FromMinutes(15));
            return products;
        }

        public async Task<LoanProductResponseDto> GetByIdAsync(int id, CancellationToken cancellationToken = default)
        {
            var product = await _loanProductRepository.GetByIdAsync(id, cancellationToken);

            if (product == null || product.IsDeleted)
                throw new BusinessException("PROD_001", "El producto de préstamo no existe o ha sido eliminado.", HttpStatusCode.NotFound);

            return _mapper.Map<LoanProductResponseDto>(product);

        }

        public async Task<LoanProductResponseDto> CreateAsync(CreateLoanProductDto dto, string currentUser, CancellationToken cancellationToken = default)
        {
            ValidateRules(dto.MinTermMonths, dto.MaxTermMonths, dto.DefaultInterestRate, dto.LateFeeRate);

            var normalizedName = TextNormalizer.NormalizeName(dto.Name);

            var existingProduct = await _loanProductRepository.ExistsByNameAsync(normalizedName, null, cancellationToken);
            if (existingProduct)
                throw new BusinessException("PROD_006", "Ya existe un producto de préstamo con el mismo nombre.", HttpStatusCode.Conflict);

            var entity = _mapper.Map<LoanProduct>(dto);
            entity.Name = normalizedName;
            entity.CreateBy = currentUser;

            await _loanProductRepository.AddAsync(entity, cancellationToken);
            await _loanProductRepository.SaveChangesAsync(cancellationToken);
            _cache.Remove(ActiveProductsCacheKey);
            _logger.LogInformation("Producto de préstamo creado: {ProductName} por {User}", entity.Name, currentUser);

            return _mapper.Map<LoanProductResponseDto>(entity);
        }

        public async Task<LoanProductResponseDto> UpdateAsync(int id, UpdateLoanProductDto dto, string currentUser, CancellationToken cancellationToken = default)
        {

            var existing = await _loanProductRepository.GetByIdAsync(id, cancellationToken);
            if (existing == null || existing.IsDeleted)
                throw new BusinessException("PROD_001", "El producto de préstamo no existe o ha sido eliminado.", HttpStatusCode.NotFound);

            ValidateRules(dto.MinTermMonths, dto.MaxTermMonths, dto.DefaultInterestRate, dto.LateFeeRate);

            var normalizedName = TextNormalizer.NormalizeName(dto.Name);
            var exists = await _loanProductRepository.ExistsByNameAsync(normalizedName, id, cancellationToken);
            if (exists)
                throw new BusinessException("PROD_002", $"Ya existe otro producto financiero llamado '{normalizedName}'.", HttpStatusCode.Conflict);

            // AutoMapper copia los valores nuevos encima de la entidad existente
            _mapper.Map(dto, existing);
            existing.Name = normalizedName;
            existing.ModifiedBy = currentUser;
            existing.ModificationDate = DateTime.UtcNow;

            _loanProductRepository.Update(existing);
            await _loanProductRepository.SaveChangesAsync(cancellationToken);
            _cache.Remove(ActiveProductsCacheKey);

            _logger.LogInformation("Producto financiero ID {Id} actualizado por {User}", id, currentUser);

            return _mapper.Map<LoanProductResponseDto>(existing);
        }

        public async Task DeleteAsync(int id, string currentUser, CancellationToken cancellationToken = default)
        {
            var existing = await _loanProductRepository.GetByIdAsync(id, cancellationToken);
            if (existing == null || existing.IsDeleted)
                throw new BusinessException("PROD_001", "El producto de préstamo no existe o ha sido eliminado.", HttpStatusCode.NotFound);

            existing.IsDeleted = true;
            existing.Active = false;
            existing.ModifiedBy = currentUser;
            existing.ModificationDate = DateTime.UtcNow;

            _loanProductRepository.Update(existing);
            await _loanProductRepository.SaveChangesAsync(cancellationToken);
            _cache.Remove(ActiveProductsCacheKey);

            _logger.LogWarning("Producto financiero ID {Id} eliminado por {User}", id, currentUser);
        }

        private static void ValidateRules(int minTermMonths, int maxTermMonths, decimal defaultInterestRate, decimal lateFeeRate)
        {
            if (minTermMonths <= 0 || maxTermMonths <= 0 || maxTermMonths < minTermMonths)
                throw new BusinessException("PROD_003", "El plazo mínimo debe ser mayor a 0 y menor o igual al plazo máximo.", HttpStatusCode.BadRequest);

            if (defaultInterestRate < 0)
                throw new BusinessException("PROD_004", "La tasa de interés por defecto no puede ser negativa.", HttpStatusCode.BadRequest);

            if (lateFeeRate < 0)
                throw new BusinessException("PROD_005", "La tarifa de demora no puede ser negativa.", HttpStatusCode.BadRequest);
        }
    }
}
