using AutoMapper;
using CreditFlow.BussinesLogic.Dtos.Payments;
using CreditFlow.Domain.Entities;
namespace CreditFlow.BussinesLogic.Profiles
{
    public class PaymentProfile : Profile
    {
        public PaymentProfile()
        {
            CreateMap<Payment, PaymentResponseDto>()
                .ForMember(d => d.Notes, o => o.Ignore())
                .ForMember(d => d.Allocations, o => o.MapFrom(s => s.Allocations));
            CreateMap<PaymentAllocation, PaymentAllocationResponseDto>();
            CreateMap<CreatePaymentDto, Payment>()
                .ForMember(d => d.TotalPaid, o => o.MapFrom(s => s.Amount > 0 ? s.Amount : s.TotalPaid))
                .ForMember(d => d.ReceiptNumber, o => o.Ignore())
                .ForMember(d => d.IdempotencyKey, o => o.MapFrom(s => s.IdempotencyKey))
                .ForMember(d => d.Allocations, o => o.Ignore());
        }
    }
}
