using AutoMapper;
using Westpharma.Application.DTOs;
using Westpharma.Domain.Entities;

namespace Westpharma.Application.Mappings
{
    public class MappingProfile : Profile
    {
        public MappingProfile()
        {
            CreateMap<Order, OrderDto>();
        }
    }
}
