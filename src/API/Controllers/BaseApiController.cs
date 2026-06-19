using Microsoft.AspNetCore.Mvc;

namespace MARVIS.API.Controllers;

public class ApiResponse
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public object? Data { get; set; }
}

[ApiController]
[Route("api/[controller]")]
public abstract class BaseApiController : ControllerBase
{
    protected IActionResult SuccessResponse(object? data = null, string message = "")
    {
        return Ok(new ApiResponse
        {
            Success = true,
            Message = message,
            Data = data
        });
    }

    protected IActionResult ErrorResponse(string message, int statusCode = 400)
    {
        return StatusCode(statusCode, new ApiResponse
        {
            Success = false,
            Message = message
        });
    }
}
