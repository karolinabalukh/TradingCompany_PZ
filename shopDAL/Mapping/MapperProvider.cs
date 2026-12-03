using AutoMapper;
using Microsoft.Extensions.Logging.Abstractions;

namespace shopDAL_EF.Mapping
{
    public static class MapperProvider
    {
        public static IMapper Mapper { get; } =
            new MapperConfiguration(
                configuration =>
                    configuration.AddProfile<EntityToDtoProfile>(),
                NullLoggerFactory.Instance)
            .CreateMapper();
    }
}