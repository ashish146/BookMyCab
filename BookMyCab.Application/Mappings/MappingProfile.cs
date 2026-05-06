using AutoMapper;
using BookMyCab.Domain.Entities;

namespace BookMyCab.Application.Mappings;

public class MappingProfile : Profile
{
    public MappingProfile()
    {
        CreateMap<CabType, CabType>();
        CreateMap<RentalPackage, RentalPackage>();
        CreateMap<Coupon, Coupon>();
        CreateMap<User, User>().ForMember(d => d.PasswordHash, opt => opt.Ignore());
    }
}
