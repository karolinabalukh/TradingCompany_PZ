using AutoMapper;
using shopDAL_EF;
using shopDTO;

namespace shopDAL_EF.Mapping
{
    public class EntityToDtoProfile : Profile
    {
        public EntityToDtoProfile()
        {
            CreateMap<TblUser, UserDTO>()
                .ForMember(
                    destination => destination.SecretWord,
                    options => options.Ignore());
        }
    }
}