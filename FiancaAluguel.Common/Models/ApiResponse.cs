namespace FiancaAluguel.Common.Models;

public class ApiResponse<T>
{
    public bool Success { get; set; }
    public int StatusCode { get; set; }
    public string Message { get; set; }
    public T? Data { get; set; }
    public List<string>? Errors { get; set; }
    public ApiMetadata Metadata { get; set; }

    public ApiResponse()
    {
        Message = string.Empty;
        Metadata = new ApiMetadata();
        Errors = new List<string>();
    }

    public static ApiResponse<T> SuccessResponse(T data, string message = "Request successful", int statusCode = 200)
    {
        return new ApiResponse<T>
        {
            Success = true,
            StatusCode = statusCode,
            Message = message,
            Data = data,
            Metadata = new ApiMetadata()
        };
    }

    public static ApiResponse<T> CreatedResponse(T data, string message = "Resource created successfully")
    {
        return new ApiResponse<T>
        {
            Success = true,
            StatusCode = 201,
            Message = message,
            Data = data,
            Metadata = new ApiMetadata()
        };
    }

    public static ApiResponse<T> ErrorResponse(string message, int statusCode = 400, List<string>? errors = null)
    {
        return new ApiResponse<T>
        {
            Success = false,
            StatusCode = statusCode,
            Message = message,
            Data = default,
            Errors = errors ?? new List<string>(),
            Metadata = new ApiMetadata()
        };
    }

    public static ApiResponse<T> NotFoundResponse(string message = "Resource not found")
    {
        return new ApiResponse<T>
        {
            Success = false,
            StatusCode = 404,
            Message = message,
            Data = default,
            Metadata = new ApiMetadata()
        };
    }

    public static ApiResponse<T> ServerErrorResponse(string message = "Internal server error", Exception? exception = null)
    {
        var errors = new List<string>();
        if (exception != null)
        {
            errors.Add(exception.Message);
            if (exception.InnerException != null)
            {
                errors.Add($"Inner: {exception.InnerException.Message}");
            }
        }

        return new ApiResponse<T>
        {
            Success = false,
            StatusCode = 500,
            Message = message,
            Data = default,
            Errors = errors,
            Metadata = new ApiMetadata()
        };
    }
}

public class ApiMetadata
{
    public DateTime RequestTime { get; set; }
    public DateTime ResponseTime { get; set; }
    public double DurationMs { get; set; }
    public string? RequestId { get; set; }

    public ApiMetadata()
    {
        RequestTime = DateTime.UtcNow;
        ResponseTime = DateTime.UtcNow;
        DurationMs = 0;
        RequestId = Guid.NewGuid().ToString();
    }

    public void CalculateDuration()
    {
        ResponseTime = DateTime.UtcNow;
        DurationMs = (ResponseTime - RequestTime).TotalMilliseconds;
    }
}
