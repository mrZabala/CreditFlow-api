using AutoMapper;
using CreditFlow.BussinesLogic.Dtos.LoanProducts;
using CreditFlow.Domain.Entities;

namespace CreditFlow.BussinesLogic.Profiles
{
    public class LoanProductProfile : Profile
    {
        public LoanProductProfile()
        {
            CreateMap<CreateLoanProductDto, LoanProduct>();
            CreateMap<UpdateLoanProductDto, LoanProduct>();
            CreateMap<LoanProduct, LoanProductResponseDto>();
        }
    }
}
