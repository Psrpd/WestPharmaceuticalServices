using Westpharma.Domain.Entities;

namespace Westpharma.Application.Interfaces
{
    public interface IOrderRepository
    {
        Task<Order?> GetByIdAsync(int id);
        Task<IEnumerable<Order>> GetAllAsync();
        Task<bool> ApproveOrderAsync(int orderId, string userId, byte[] rowVersion);
        void Add(Order order);
        void Update(Order order);
        void Delete(Order order);
    }

    public interface IAuditLogRepository
    {
        void Add(AuditLog log);
        Task<IEnumerable<AuditLog>> GetAllAsync();
    }

    public interface IUnitOfWork : IDisposable
    {
        IOrderRepository Orders { get; }
        IAuditLogRepository AuditLogs { get; }
        Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
    }
}
