using Application.DTO;
using static Application.DTO.Auth;
using InfraStructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Threading.Tasks;

namespace WebApi.Controllers
{
    [Route("api/platform")]
    [ApiController]
    public class PlatformSeedController : ControllerBase
    {
        [HttpPost("seed-dummy-data")]
        public async Task<IActionResult> SeedDummyData([FromServices] IServiceProvider serviceProvider)
        {
            try
            {
                await DukaanOnlineDataSeeder.SeedAsync(serviceProvider);

                return Ok(new GenericResponse<object>
                {
                    Success = true,
                    Message = "DukaanOnline test dummy data seeded successfully across all industry verticals and user roles.",
                    Content = GetCredentialsSummary()
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new GenericResponse<string>
                {
                    Success = false,
                    Message = $"Data seeding encountered an error: {ex.Message}"
                });
            }
        }

        [HttpGet("credentials")]
        public IActionResult GetCredentials()
        {
            return Ok(new GenericResponse<object>
            {
                Success = true,
                Message = "DukaanOnline Test Credentials Reference Guide",
                Content = GetCredentialsSummary()
            });
        }

        private static object GetCredentialsSummary()
        {
            return new
            {
                SuperAdmin = new
                {
                    Role = "SuperAdministrator",
                    Email = "superadmin@dukaanonline.com",
                    Password = "SuperAdmin@123",
                    PortalUrl = "/super-admin/dashboard",
                    LoginUrl = "/super-admin/login",
                    Description = "Full platform control, demo reviews, merchant approvals, hold management."
                },
                KiranaStore = new
                {
                    StoreName = "FreshMart Daily Kirana",
                    Slug = "fresh-mart",
                    Industry = "KiranaGrocery",
                    Template = "FreshMart",
                    Status = "Active",
                    StorefrontUrl = "/store/fresh-mart",
                    StoreAdminEmail = "kirana.seller@dukaanonline.com",
                    StoreAdminPassword = "Seller@123",
                    StoreAdminPortal = "/admin/dashboard",
                    SellerPortal = "/store/fresh-mart/seller/dashboard",
                    Categories = new[] { "Fresh Vegetables & Fruits", "Dairy, Bread & Eggs", "Atta, Rice & Dal", "Oils, Ghee & Masalas", "Snacks & Munchies" }
                },
                FashionStore = new
                {
                    StoreName = "Fashor Boutique & Trends",
                    Slug = "fashor-boutique",
                    Industry = "ClothingFashion",
                    Template = "FASHOR",
                    Status = "Active",
                    StorefrontUrl = "/store/fashor-boutique",
                    StoreAdminEmail = "fashion.seller@dukaanonline.com",
                    StoreAdminPassword = "Seller@123",
                    StoreAdminPortal = "/admin/dashboard",
                    SellerPortal = "/store/fashor-boutique/seller/dashboard",
                    Categories = new[] { "Men's Formal & Casual", "Women's Ethnic & Fusion", "Denim & Streetwear" }
                },
                RestaurantStore = new
                {
                    StoreName = "Foodly Cloud Kitchen & Bistro",
                    Slug = "foodly-kitchen",
                    Industry = "FoodRestaurant",
                    Template = "FOODLY",
                    Status = "Active",
                    StorefrontUrl = "/store/foodly-kitchen",
                    StoreAdminEmail = "foodly.seller@dukaanonline.com",
                    StoreAdminPassword = "Seller@123",
                    StoreAdminPortal = "/admin/dashboard",
                    SellerPortal = "/store/foodly-kitchen/seller/dashboard",
                    Categories = new[] { "Chef's Main Course", "Dum Biryani & Rice", "Tandoori Breads", "Desserts & Beverages" }
                },
                SuspendedStore = new
                {
                    StoreName = "Patel Provisions & General Store",
                    Slug = "patel-provisions",
                    Industry = "KiranaGrocery",
                    Status = "OnHold (HTTP 503 Public Storefront Suspension Screen)",
                    HoldReason = "Platform Subscription Invoice #INV-2026-PATEL-10 is overdue by 30 days.",
                    StorefrontUrl = "/store/patel-provisions",
                    SellerEmail = "patel.seller@dukaanonline.com",
                    SellerPassword = "Seller@123",
                    SellerLoginUrl = "/admin/login",
                    Description = "Storefront displays hold page; seller can still log in to view invoices and account notifications."
                },
                ShopperAccounts = new[]
                {
                    new
                    {
                        Name = "Aarav Verma",
                        Email = "customer@dukaanonline.com",
                        Password = "Customer@123",
                        City = "Bengaluru",
                        Notes = "Pre-configured delivery address in Bengaluru. Use to test cart and checkout."
                    },
                    new
                    {
                        Name = "Rahul Sharma",
                        Email = "rahul.sharma@example.com",
                        Password = "Customer@123",
                        City = "New Delhi",
                        Notes = "Registered shopper account for testing multi-customer flows."
                    }
                }
            };
        }
    }
}
