using AutoMapper;
using UserManagement.Application.DTO;
using UserManagement.Domain;

namespace UserManagement.Application.Mappings
{
    public class UserMappingProfile : Profile
    {
        public UserMappingProfile()
        {
            CreateMap<UserDto, ApplicationUser>();
            CreateMap<RegisterDto, ApplicationUser>()
                .ForMember(u => u.UserName, opt => opt.MapFrom(u => u.Email));
            CreateMap<ApplicationUser, UserListDto>();
        }
    }
}
