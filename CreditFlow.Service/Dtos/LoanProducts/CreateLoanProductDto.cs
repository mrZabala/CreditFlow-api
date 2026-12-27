using System.ComponentModel.DataAnnotations;

namespace CreditFlow.BussinesLogic.Dtos.LoanProducts
{
    public class CreateLoanProductDto
    {
        [Required(ErrorMessage = "El nombre del producto es obligatorio.")]
        [MaxLength(100, ErrorMessage = "El nombre no puede superar los 100 caracteres.")]
        public string Name { get; set; } = string.Empty;

        [Range(0, 100, ErrorMessage = "La tasa de interés debe estar entre 0% y 100%.")]
        public decimal DefaultInterestRate { get; set; }

        [Range(0, 100, ErrorMessage = "La tasa de mora debe estar entre 0% y 100%.")]
        public decimal LateFeeRate { get; set; }

        [Range(1, 360, ErrorMessage = "El plazo mínimo debe ser al menos 1 mes.")]
        public int MinTermMonths { get; set; }

        [Range(1, 360, ErrorMessage = "El plazo máximo no puede superar 360 meses.")]
        public int MaxTermMonths { get; set; }
    }
}
