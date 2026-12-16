using Application.DTO;
using Application.Interfaces.IRepository;
using AutoMapper;
using Domain.Entities;
using MediatR;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using static Application.DTO.Auth;

namespace Application.Features.Queries
{
    public class GetAllProductsQuery : IRequest<GenericResponse<PagedResult<ProductDto>>>
    {
        public string? SearchTerm { get; }
        public int PageNumber { get; }
        public int PageSize { get; }

        public GetAllProductsQuery(string? searchTerm = null, int pageNumber = 1, int pageSize = 10)
        {
            SearchTerm = searchTerm;
            PageNumber = pageNumber < 1 ? 1 : pageNumber;
            PageSize = pageSize < 1 ? 10 : pageSize;
        }

        internal class GetAllProductsQueryHandler : IRequestHandler<GetAllProductsQuery, GenericResponse<PagedResult<ProductDto>>>
        {
            private readonly IUnitOfWork _unitOfWork;
            private readonly IMapper _mapper;

            public GetAllProductsQueryHandler(IUnitOfWork unitOfWork, IMapper mapper)
            {
                _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
                _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
            }

            public async Task<GenericResponse<PagedResult<ProductDto>>> Handle(GetAllProductsQuery request, CancellationToken cancellationToken)
            {
                var searchTerm = request.SearchTerm?.Trim();
                var (productData, totalCount) = await _unitOfWork.productRepository.GetPagedWithVariantsAndSizesAsync(
                    searchTerm, request.PageNumber, request.PageSize, cancellationToken);

                var productRecord = _mapper.Map<IEnumerable<ProductDto>>(productData) ?? Enumerable.Empty<ProductDto>();

                var totalPages = (int)Math.Ceiling((double)totalCount / request.PageSize);

                var pagedResult = new PagedResult<ProductDto>
                {
                    Items = productRecord,
                    PageNumber = request.PageNumber,
                    PageSize = request.PageSize,
                    TotalCount = totalCount,
                    TotalPages = totalPages
                };

                return new GenericResponse<PagedResult<ProductDto>>
                {
                    Message = "Data fetched successfully",
                    Error = null,
                    Content = pagedResult,
                    Success = true
                };
            }
        }
    }
}
