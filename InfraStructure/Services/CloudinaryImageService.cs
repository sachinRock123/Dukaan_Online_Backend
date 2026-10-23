using Application.Common.Interfaces;
using CloudinaryDotNet;
using CloudinaryDotNet.Actions;
using Microsoft.Extensions.Configuration;
using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace InfraStructure.Services
{
    public class CloudinaryImageService : IImageStorageService
    {
        private readonly Cloudinary _cloudinary;

        public CloudinaryImageService(IConfiguration configuration)
        {
            var cloudName = configuration["Cloudinary:CloudName"];
            var apiKey = configuration["Cloudinary:ApiKey"];
            var apiSecret = configuration["Cloudinary:ApiSecret"];

            var account = new Account(cloudName, apiKey, apiSecret);
            _cloudinary = new Cloudinary(account);
        }

        public async Task<string?> UploadImageAsync(byte[] image, string fileName, CancellationToken cancellationToken = default)
        {
            using var stream = new MemoryStream(image);
            var uploadParams = new ImageUploadParams
            {
                File = new FileDescription(fileName, stream),
                Folder = "E-commerce"
            };

            var result = await _cloudinary.UploadAsync(uploadParams, cancellationToken);
            return result.SecureUrl?.AbsoluteUri;
        }
    }
}
