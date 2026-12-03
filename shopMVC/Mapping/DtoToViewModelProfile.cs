using AutoMapper;
using shopDTO;
using shopMVC.Models;

namespace shopMVC.Mapping
{
    public class DtoToViewModelProfile : Profile
    {
        public DtoToViewModelProfile()
        {
            CreateMap<ProductDTO, ProductDisplayViewModel>();
        }
    }
}