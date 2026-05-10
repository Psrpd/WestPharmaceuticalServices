using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Westpharma.Application.DTOs;
using Westpharma.Application.Interfaces;
using Westpharma.Domain.Entities;
using Westpharma.Domain.Enums;
using Westpharma.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;

namespace Westpharma.API.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class OrdersController : ControllerBase
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUserService _currentUser;
        private readonly UserManager<ApplicationUser> _userManager;

        public OrdersController(IUnitOfWork unitOfWork, ICurrentUserService currentUser, UserManager<ApplicationUser> userManager)
        {
            _unitOfWork = unitOfWork;
            _currentUser = currentUser;
            _userManager = userManager;
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<OrderDto>>> GetOrders()
        {
            var userId = _currentUser.UserId;
            var role = _currentUser.Role;

            var ordersQuery = (await _unitOfWork.Orders.GetAllAsync()).AsQueryable();

            if (User.IsInRole("Admin"))
            {
                // Admin sees all
            }
            else if (User.IsInRole("Manager"))
            {
                var userIdsWithUserRole = (await _userManager.GetUsersInRoleAsync("User")).Select(u => u.Id).ToList();
                ordersQuery = ordersQuery.Where(o => o.CreatedById == userId || userIdsWithUserRole.Contains(o.CreatedById));
            }
            else // Default to User
            {
                ordersQuery = ordersQuery.Where(o => o.CreatedById == userId);
            }

            var result = new List<OrderDto>();
            foreach (var o in ordersQuery)
            {
                var creator = await _userManager.FindByIdAsync(o.CreatedById);
                var approver = o.ApprovedById != null ? await _userManager.FindByIdAsync(o.ApprovedById) : null;
                
                result.Add(new OrderDto
                {
                    Id = o.Id,
                    Description = o.Description,
                    Amount = o.Amount,
                    Status = o.Status,
                    CreatedById = o.CreatedById,
                    CreatedByName = creator?.FullName,
                    CreatedDate = o.CreatedDate,
                    ApprovedById = o.ApprovedById,
                    ApprovedByName = approver?.FullName,
                    ApprovedDate = o.ApprovedDate,
                    RowVersion = o.RowVersion
                });
            }

            return Ok(result);
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<OrderDto>> GetOrderById(int id)
        {
            var o = await _unitOfWork.Orders.GetByIdAsync(id);
            if (o == null) return NotFound();

            var userId = _currentUser.UserId;
            var role = _currentUser.Role;

            if (!User.IsInRole("Admin"))
            {
                if (User.IsInRole("Manager"))
                {
                    var userIdsWithUserRole = (await _userManager.GetUsersInRoleAsync("User")).Select(u => u.Id).ToList();
                    if (o.CreatedById != userId && !userIdsWithUserRole.Contains(o.CreatedById))
                        return Forbid();
                }
                else if (o.CreatedById != userId) // User role
                {
                    return Forbid();
                }
            }

            var creator = await _userManager.FindByIdAsync(o.CreatedById);
            var approver = o.ApprovedById != null ? await _userManager.FindByIdAsync(o.ApprovedById) : null;

            return Ok(new OrderDto
            {
                Id = o.Id,
                Description = o.Description,
                Amount = o.Amount,
                Status = o.Status,
                CreatedById = o.CreatedById,
                CreatedByName = creator?.FullName,
                CreatedDate = o.CreatedDate,
                ApprovedById = o.ApprovedById,
                ApprovedByName = approver?.FullName,
                ApprovedDate = o.ApprovedDate,
                RowVersion = o.RowVersion
            });
        }

        [HttpPost]
        public async Task<ActionResult<OrderDto>> CreateOrder(CreateOrderDto dto)
        {
            var order = new Order
            {
                Description = dto.Description,
                Amount = dto.Amount,
                CreatedById = _currentUser.UserId!,
                Status = OrderStatus.Pending
            };

            _unitOfWork.Orders.Add(order);
            await _unitOfWork.SaveChangesAsync();

            return Ok(new OrderDto { Id = order.Id, Description = order.Description, Amount = order.Amount, Status = order.Status });
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateOrder(int id, UpdateOrderDto dto)
        {
            var order = await _unitOfWork.Orders.GetByIdAsync(id);
            if (order == null) return NotFound();

            if (order.Status != OrderStatus.Pending)
                return BadRequest("Only pending orders can be updated.");

            if (order.CreatedById != _currentUser.UserId)
                return Forbid();

            order.Description = dto.Description;
            order.Amount = dto.Amount;
            
            try
            {
                _unitOfWork.Orders.Update(order);
                await _unitOfWork.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                return Conflict("The order has been modified by another user.");
            }

            return NoContent();
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteOrder(int id)
        {
            var order = await _unitOfWork.Orders.GetByIdAsync(id);
            if (order == null) return NotFound();

            if (order.Status != OrderStatus.Pending)
                return BadRequest("Only pending orders can be deleted.");

            if (order.CreatedById != _currentUser.UserId)
                return Forbid();

            _unitOfWork.Orders.Delete(order);
            await _unitOfWork.SaveChangesAsync();

            return NoContent();
        }

        [HttpPost("{id}/approve")]
        [Authorize(Roles = "Admin,Manager")]
        public async Task<IActionResult> ApproveOrder(int id, ApproveOrderDto dto)
        {
            var order = await _unitOfWork.Orders.GetByIdAsync(id);
            if (order == null) return NotFound();

            if (order.Status != OrderStatus.Pending)
                return BadRequest("Order is not in pending status.");

            if (order.CreatedById == _currentUser.UserId)
                return BadRequest("You cannot approve your own order.");

            if (User.IsInRole("Manager") && !User.IsInRole("Admin"))
            {
                if (order.Amount >= 10000)
                    return BadRequest("Managers can only approve orders below 10,000.");
            }

            var success = await _unitOfWork.Orders.ApproveOrderAsync(order.Id, _currentUser.UserId!, dto.RowVersion);
            
            if (!success)
                return BadRequest("Approval failed. Possibly due to concurrency or order status change.");

            return Ok();
        }

        [HttpPost("{id}/reject")]
        [Authorize(Roles = "Admin,Manager")]
        public async Task<IActionResult> RejectOrder(int id)
        {
            var order = await _unitOfWork.Orders.GetByIdAsync(id);
            if (order == null) return NotFound();

            if (order.Status != OrderStatus.Pending)
                return BadRequest("Order is not in pending status.");

            if (order.CreatedById == _currentUser.UserId)
                return BadRequest("You cannot reject your own order.");

            order.Status = OrderStatus.Rejected;
            _unitOfWork.Orders.Update(order);
            
            var user = await _userManager.FindByIdAsync(_currentUser.UserId!);
            _unitOfWork.AuditLogs.Add(new AuditLog
            {
                Action = "Reject",
                EntityName = "Order",
                EntityId = order.Id.ToString(),
                UserId = user!.Id,
                UserEmail = user.Email!,
                Details = "Order rejected by " + user.FullName
            });

            await _unitOfWork.SaveChangesAsync();

            return Ok();
        }
    }
}
