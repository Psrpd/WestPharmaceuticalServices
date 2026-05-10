using Microsoft.EntityFrameworkCore;
using Westpharma.Application.Interfaces;
using Westpharma.Domain.Entities;
using Westpharma.Infrastructure.Persistence;
using System.Data;

namespace Westpharma.Infrastructure.Persistence
{
    public class OrderRepository : IOrderRepository
    {
        private readonly ApplicationDbContext _context;

        public OrderRepository(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<Order?> GetByIdAsync(int id)
        {
            return await _context.Orders.FindAsync(id);
        }

        public async Task<IEnumerable<Order>> GetAllAsync()
        {
            return await _context.Orders.ToListAsync();
        }

        public void Add(Order order)
        {
            _context.Orders.Add(order);
        }

        public void Update(Order order)
        {
            _context.Orders.Update(order);
        }

        public void Delete(Order order)
        {
            _context.Orders.Remove(order);
        }

        public async Task<bool> ApproveOrderAsync(int orderId, string userId, byte[] rowVersion)
        {
            var idParam = new Microsoft.Data.SqlClient.SqlParameter("@OrderId", orderId);
            var userParam = new Microsoft.Data.SqlClient.SqlParameter("@ApprovedBy", userId);
            var rvParam = new Microsoft.Data.SqlClient.SqlParameter("@RowVersion", SqlDbType.VarBinary, 8) { Value = rowVersion };

            try
            {
                await _context.Database.ExecuteSqlRawAsync("EXEC sp_ApproveOrder @OrderId, @ApprovedBy, @RowVersion", idParam, userParam, rvParam);
                return true;
            }
            catch
            {
                return false;
            }
        }
    }

    public class AuditLogRepository : IAuditLogRepository
    {
        private readonly ApplicationDbContext _context;

        public AuditLogRepository(ApplicationDbContext context)
        {
            _context = context;
        }

        public void Add(AuditLog log)
        {
            _context.AuditLogs.Add(log);
        }

        public async Task<IEnumerable<AuditLog>> GetAllAsync()
        {
            return await _context.AuditLogs.ToListAsync();
        }
    }

    public class UnitOfWork : IUnitOfWork
    {
        private readonly ApplicationDbContext _context;
        private IOrderRepository? _orders;
        private IAuditLogRepository? _auditLogs;

        public UnitOfWork(ApplicationDbContext context)
        {
            _context = context;
        }

        public IOrderRepository Orders => _orders ??= new OrderRepository(_context);
        public IAuditLogRepository AuditLogs => _auditLogs ??= new AuditLogRepository(_context);

        public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            return await _context.SaveChangesAsync(cancellationToken);
        }

        public void Dispose()
        {
            _context.Dispose();
        }
    }
}
