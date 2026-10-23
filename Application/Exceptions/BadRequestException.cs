using Microsoft.AspNetCore.Http;
using System;

namespace Application.Exceptions
{
    public class BadRequestException : AppException
    {
        public BadRequestException(string message, string? errorCode = "BAD_REQUEST", Exception? innerException = null)
            : base(message, StatusCodes.Status400BadRequest, errorCode, innerException)
        {
        }
    }
}
