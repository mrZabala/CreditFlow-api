using AutoMapper;
using CreditFlow.BussinesLogic.Dtos.Clients;
using CreditFlow.Domain.Entities;
namespace CreditFlow.BussinesLogic.Profiles
{
    public class ClientProfile : Profile 
    { 
        public ClientProfile() 
        { 
            CreateMap<Client, ClientResponseDto>(); 
            CreateMap<CreateClientDto, Client>(); 
            CreateMap<UpdateClientDto, Client>(); 
        } 
    }
}
