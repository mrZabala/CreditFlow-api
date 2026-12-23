using AutoMapper;
using CreditFlow.BussinesLogic.Dtos.Clients;
using CreditFlow.BussinesLogic.Services.Abstract;
using CreditFlow.Common.Exceptions;
using CreditFlow.Common.Helpers;
using CreditFlow.Common.Models;
using CreditFlow.DataAccess.Repositories.Abstract;
using CreditFlow.Domain.Entities;
using Microsoft.Extensions.Logging;
using System.Net;

namespace CreditFlow.BussinesLogic.Services.Concrete
{
    public class ClientService : IClientService
    {
        private readonly IClienteRepository _clientRepository; // Si tu interfaz se llama IClientRepository, ajusta aquí
        private readonly IMapper _mapper;
        private readonly ILogger<ClientService> _logger;

        public ClientService(
            IClienteRepository clientRepository,
            IMapper mapper,
            ILogger<ClientService> logger)
        {
            _clientRepository = clientRepository;
            _mapper = mapper;
            _logger = logger;
        }

        public async Task<ClientResponseDto> CreateAsync(CreateClientDto request, CancellationToken cancellationToken = default)
        {
            ValidateRules(request.CreditLimit);

            var normalizedDocumentNumber = NormalizeDocument(request.DocumentNumber);
            var normalizedEmail = request.Email.Trim().ToLowerInvariant();
            var normalizedName = TextNormalizer.NormalizeName(request.FullName);

            // 1. Validar documento único
            if (await _clientRepository.ExistsByDocumentNumberAsync(normalizedDocumentNumber, null, cancellationToken))
                throw new BusinessException("CLIENT_001", "Ya existe un cliente con el mismo número de documento.", HttpStatusCode.Conflict);

            // 2. Validar correo único
            if (await _clientRepository.ExistsByEmailAsync(normalizedEmail, null, cancellationToken))
                throw new BusinessException("CLIENT_003", "Ya existe un cliente registrado con el mismo correo electrónico.", HttpStatusCode.Conflict);

            // 3. Mapear y asignar datos normalizados
            var client = _mapper.Map<Client>(request);
            client.FullName = normalizedName;
            client.DocumentNumber = normalizedDocumentNumber;
            client.Email = normalizedEmail;

            await _clientRepository.AddAsync(client, cancellationToken);
            await _clientRepository.SaveChangesAsync(cancellationToken);

            _logger.LogInformation("Cliente '{FullName}' (Doc: {DocumentNumber}) creado con ID {Id}", client.FullName, client.DocumentNumber, client.Id);

            return _mapper.Map<ClientResponseDto>(client);
        }

        public async Task<ClientResponseDto> UpdateAsync(int id, UpdateClientDto request, CancellationToken cancellationToken = default)
        {
            var existingClient = await _clientRepository.GetByIdAsync(id, cancellationToken);
            if (existingClient == null || existingClient.IsDeleted)
                throw new BusinessException("CLIENT_002", $"No se encontró el cliente con ID {id}.", HttpStatusCode.NotFound);

            ValidateRules(request.CreditLimit);

            var normalizedDocumentNumber = NormalizeDocument(request.DocumentNumber);
            var normalizedEmail = request.Email.Trim().ToLowerInvariant();
            var normalizedName = TextNormalizer.NormalizeName(request.FullName);

            // Excluimos el propio ID al verificar duplicados
            if (await _clientRepository.ExistsByDocumentNumberAsync(normalizedDocumentNumber, id, cancellationToken))
                throw new BusinessException("CLIENT_001", "Ya existe otro cliente con el mismo número de documento.", HttpStatusCode.Conflict);

            if (await _clientRepository.ExistsByEmailAsync(normalizedEmail, id, cancellationToken))
                throw new BusinessException("CLIENT_003", "Ya existe otro cliente con el mismo correo electrónico.", HttpStatusCode.Conflict);

            _mapper.Map(request, existingClient);
            existingClient.FullName = normalizedName;
            existingClient.DocumentNumber = normalizedDocumentNumber;
            existingClient.Email = normalizedEmail;
            existingClient.ModificationDate = DateTime.UtcNow;

            _clientRepository.Update(existingClient);
            await _clientRepository.SaveChangesAsync(cancellationToken);

            _logger.LogInformation("Cliente ID {Id} actualizado correctamente.", id);

            return _mapper.Map<ClientResponseDto>(existingClient);
        }

        public async Task<IReadOnlyList<ClientResponseDto>> GetAllAsync(CancellationToken cancellationToken = default)
        {
            var clients = await _clientRepository.GetAllAsync(cancellationToken);

            var activeClients = clients
                .Where(c => !c.IsDeleted)
                .OrderBy(c => c.FullName)
                .ToList();

            return _mapper.Map<IReadOnlyList<ClientResponseDto>>(activeClients);
        }

        public async Task<ClientResponseDto> GetByIdAsync(int id, CancellationToken cancellationToken = default)
        {
            var client = await _clientRepository.GetByIdAsync(id, cancellationToken);
            if (client == null || client.IsDeleted)
                throw new BusinessException("CLIENT_002", $"No se encontró el cliente con ID {id}.", HttpStatusCode.NotFound);

            return _mapper.Map<ClientResponseDto>(client);
        }

        public async Task<Client?> GetByDocumentNumberAsync(string normalizedDocumentNumber, CancellationToken cancellationToken = default)
        {
            var cleanDoc = NormalizeDocument(normalizedDocumentNumber);
            return await _clientRepository.GetByDocumentNumberAsync(cleanDoc, cancellationToken);
        }

        public async Task<bool> ExistsByDocumentNumberAsync(string normalizedDocumentNumber, int? excludeId = null, CancellationToken cancellationToken = default)
        {
            var cleanDoc = NormalizeDocument(normalizedDocumentNumber);
            return await _clientRepository.ExistsByDocumentNumberAsync(cleanDoc, excludeId, cancellationToken);
        }

        public async Task<bool> ExistsByEmailAsync(string normalizedEmail, int? excludeId = null, CancellationToken cancellationToken = default)
        {
            var cleanEmail = normalizedEmail.Trim().ToLowerInvariant();
            return await _clientRepository.ExistsByEmailAsync(cleanEmail, excludeId, cancellationToken);
        }

        public async Task<bool> HasActiveLoansAsync(int clientId, CancellationToken cancellationToken = default)
        {
            return await _clientRepository.HasActiveLoansAsync(clientId, cancellationToken);
        }

        public async Task<PagedResponseDto<ClientResponseDto>> GetPagedAsync(PagedRequestDto request, CancellationToken cancellationToken = default)
        {
            var result = await _clientRepository.GetPagedAsync(request, cancellationToken);
            return new PagedResponseDto<ClientResponseDto>
            {
                Items = _mapper.Map<IReadOnlyList<ClientResponseDto>>(result.Items),
                PageNumber = request.PageNumber,
                PageSize = request.PageSize,
                TotalCount = result.TotalCount
            };
        }

        public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
        {
            var client = await _clientRepository.GetByIdAsync(id, cancellationToken);
            if (client == null) throw new BusinessException("CLIENT_002", $"No se encontró el cliente con ID {id}.", HttpStatusCode.NotFound);
            if (await _clientRepository.HasActiveLoansAsync(id, cancellationToken))
                throw new BusinessException("CLIENT_006", "No se puede eliminar un cliente con préstamos activos.", HttpStatusCode.Conflict);
            _clientRepository.Delete(client);
            await _clientRepository.SaveChangesAsync(cancellationToken);
        }

        private static void ValidateRules(decimal creditLimit)
        {
            if (creditLimit < 0)
                throw new BusinessException("CLIENT_005", "El límite de crédito no puede ser negativo.", HttpStatusCode.BadRequest);
        }

        private static string NormalizeDocument(string documentNumber)
        {
            return documentNumber.Trim().Replace("-", "").Replace(" ", "").ToUpperInvariant();
        }
    }
}