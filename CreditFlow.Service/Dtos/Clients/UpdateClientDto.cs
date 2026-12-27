using CreditFlow.Common.Enums;
namespace CreditFlow.BussinesLogic.Dtos.Clients
{
    public class UpdateClientDto : CreateClientDto
    {

        public int Id { get; set; }
        public bool Active { get; set; }
    }
}
