using System.ComponentModel.DataAnnotations;
using Westpharma.Domain.Enums;

namespace Westpharma.Domain.Entities
{
    public class Order
    {
        public int Id { get; set; }
        public string Description { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        public OrderStatus Status { get; set; } = OrderStatus.Pending;
        
        public string CreatedById { get; set; } = string.Empty;
        public DateTime CreatedDate { get; set; } = DateTime.UtcNow;
        
        public string? ApprovedById { get; set; }
        public DateTime? ApprovedDate { get; set; }

        [Timestamp]
        public byte[] RowVersion { get; set; } = Array.Empty<byte>();
    }
}
