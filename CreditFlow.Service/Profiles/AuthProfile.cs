using AutoMapper;
using CreditFlow.BussinesLogic.Dtos.Auth;
using CreditFlow.Domain.Entities.Auth;
namespace CreditFlow.BussinesLogic.Profiles
{
    public class AuthProfile : Profile
    {
        public AuthProfile()
        { CreateMap<User, UserResponseDto>()
          .ForMember(d => d.Role, o => o.
           MapFrom(s => s.Role.Name));
           CreateMap<RegisterUserDto, User>();
        }
    }
}
