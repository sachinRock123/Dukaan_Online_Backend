using Domain.Entities;
using static Application.DTO.Auth;

namespace Application.Features.CustomerAddresses.Mappers
{
    public static class CustomerAddressMappingExtensions
    {
        public static CustomerAddressDto ToDto(this CustomerAddress address)
        {
            return new CustomerAddressDto
            {
                CustomerAddressId = address.CustomerAddressId,
                CustomerId = address.CustomerId,
                FullName = address.FullName,
                Phone = address.Phone,
                Pincode = address.Pincode,
                Locality = address.Locality,
                AddressLine1 = address.AddressLine1,
                City = address.City,
                State = address.State,
                Landmark = address.Landmark,
                AlternatePhone = address.AlternatePhone,
                LocationTypeTag = address.LocationTypeTag,
                IsDefault = address.IsDefault
            };
        }

        public static bool IsValidAddress(CustomerAddressDto? address)
        {
            if (address == null) return false;

            return !string.IsNullOrWhiteSpace(address.FullName)
                && !string.IsNullOrWhiteSpace(address.Phone)
                && address.Phone.Trim().Length == 10
                && !string.IsNullOrWhiteSpace(address.Pincode)
                && address.Pincode.Trim().Length == 6
                && !string.IsNullOrWhiteSpace(address.Locality)
                && !string.IsNullOrWhiteSpace(address.AddressLine1)
                && !string.IsNullOrWhiteSpace(address.City)
                && !string.IsNullOrWhiteSpace(address.State);
        }

        public static string NormalizeAddressType(string? locationTypeTag)
        {
            if (string.IsNullOrWhiteSpace(locationTypeTag)) return "HOME";
            var normalized = locationTypeTag.Trim().ToUpperInvariant();
            if (normalized == "OFFICE" || normalized == "WORK") return "OFFICE";
            if (normalized == "OTHER") return "OTHER";
            return "HOME";
        }
    }
}
