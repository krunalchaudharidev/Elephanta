using System;

namespace Elephanta.Application.Common
{
    // Standard API response wrapper used by controllers.
    public class ApiResponse
    {
        public bool IsSuccess { get; set; }
        public string Message { get; set; } = string.Empty;
        public Guid Id { get; set; } = Guid.Empty;

        public ApiResponse()
        {
        }

        public ApiResponse(bool isSuccess, string message)
        {
            IsSuccess = isSuccess;
            Message = message;
        }

        public ApiResponse(bool isSuccess, string message, Guid id)
        {
            IsSuccess = isSuccess;
            Message = message;
            Id = id;
        }

    }

    public class ApiResponse<T> : ApiResponse
    {
        public T? Data { get; set; }

        public ApiResponse(bool isSuccess, string message, T data)
            : base(isSuccess, message)
        {
            Data = data;
        }
    }
}
