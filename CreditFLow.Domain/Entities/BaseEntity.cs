using CreditFlow.Common.Models.Base;
using System.ComponentModel.DataAnnotations;

namespace CreditFlow.Domain.Entities
{
    public abstract class BaseEntity : IAuditableEntity
    {
        [Key]
        public int Id { get; set; }
        public DateTime CreationDate { get; set; }
        public bool Active { get; set; } = true;
        public bool IsDeleted { get; set; } = false;
        public DateTime? ModificationDate { get; set; }
        public string CreateBy { get; set; } = string.Empty;
        public string ModifiedBy { get; set; } = string.Empty;

    }
}
