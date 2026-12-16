using Application.DTO;
using Application.DTO.Payment;
using AutoMapper;
using Domain.Entities;
using static Application.DTO.Auth;

namespace Application.Mappings
{
    public class MappingProfile : Profile
    {
        public MappingProfile()
        {
            // Map ProductDto to Product
            CreateMap<ProductDto, Product>()
                .ForMember(dest => dest.ProductVariants, opt => opt.MapFrom(src => src.ProductVariants));

            // Map Product to ProductDto
            CreateMap<Product, ProductDto>()
                .ForMember(dest => dest.ProductVariants, opt => opt.MapFrom(src => src.ProductVariants));

            // Map ProductVariantSize to ProductVariantSizeDto
            CreateMap<ProductVariantSize, ProductVariantSizeDto>()
                .ForMember(dest => dest.SizeId, opt => opt.MapFrom(src => src.SizeId))
                .ForMember(dest => dest.ProductVariantId, opt => opt.MapFrom(src => src.ProductVariantId))
                .ForMember(dest => dest.Size, opt => opt.MapFrom(src => src.Size));

            // Map Size to SizeDto and vice versa
            CreateMap<Size, SizeDto>().ReverseMap();

            // Map Razorpay payment link responses
            CreateMap<RazorpayPaymentLinkResponse, RazorpayPaymentLinkResponseDTO>().ReverseMap();

            // ReverseMap for other entities
            CreateMap<CustomerDto, Customer>().ReverseMap();
            CreateMap<BrandDto, Brand>().ReverseMap();
            CreateMap<CategoryDto, Category>().ReverseMap();

            // Map ProductDto to Product
            CreateMap<ProductDto, Product>().ReverseMap();

            // Map ProductVariantDto to ProductVariant
            CreateMap<ProductVariantDto, ProductVariant>().ReverseMap();

            // Map ProductVariantSizeDto to ProductVariantSize (foreign keys only; never instantiate new detached Size master records)
            CreateMap<ProductVariantSizeDto, ProductVariantSize>()
                .ForMember(dest => dest.SizeId, opt => opt.MapFrom(src => src.SizeId))
                .ForMember(dest => dest.ProductVariantId, opt => opt.MapFrom(src => src.ProductVariantId))
                .ForMember(dest => dest.Size, opt => opt.Ignore());

            // Map ProductVariant to ProductVariantDto and include the ProductVariantSizeDto with SizeDto
            CreateMap<ProductVariant, ProductVariantDto>()
                .ForMember(dest => dest.ProductVariantSizes, opt => opt.MapFrom(src => src.ProductVariantSizes));

            // Map SizeDto to Size and vice versa
            CreateMap<SizeDto, Size>().ReverseMap();

            // Map CartDto to Cart and vice versa
            CreateMap<CartDto, Cart>().ReverseMap();
        }
    }
}
