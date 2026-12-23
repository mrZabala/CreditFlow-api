using AutoMapper;
using CreditFlow.BussinesLogic.Dtos.Installments;
using CreditFlow.BussinesLogic.Dtos.Loans;
using CreditFlow.Domain.Entities;
namespace CreditFlow.BussinesLogic.Profiles
{
    public class LoanProfile : Profile 
    { 
        public LoanProfile() 
        { 
            CreateMap<Loan, LoanResponseDto>(); 
            CreateMap<Loan, LoanDetailResponseDto>()
                .ForMember(d => d.ClientName, o => o.MapFrom(s => s.Client == null ? null : s.Client.FullName))
                .ForMember(d => d.LoanProductName, o => o.MapFrom(s => s.LoanProduct == null ? null : s.LoanProduct.Name));
            CreateMap<Installment, InstallmentResponseDto>(); 
            CreateMap<CreateLoanDto, Loan>() 
                .ForMember(d => d.DisbursementDate, o => o.Ignore()) 
                .ForMember(d => d.FirstPaymentDate, o => o.Ignore()) 
                .ForMember(d => d.InterestRate, o => o.Ignore()) 
                .ForMember(d => d.LateFeeRate, o => o.Ignore()) 
                .ForMember(d => d.LoanNumber, o => o.Ignore()) 
                .ForMember(d => d.Installments, o => o.Ignore()); 
        }
    }
}
