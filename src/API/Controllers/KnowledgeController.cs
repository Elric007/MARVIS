using System;
using System.Threading.Tasks;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using MARVIS.Application.Features.Knowledge;

namespace MARVIS.API.Controllers;

public class KnowledgeController : BaseApiController
{
    private readonly IMediator _mediator;

    public KnowledgeController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpPost("upload")]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> Upload([FromForm] string title, IFormFile file)
    {
        if (file == null || file.Length == 0)
        {
            return ErrorResponse("No file uploaded or file is empty.");
        }

        using var stream = file.OpenReadStream();
        var command = new UploadDocumentCommand(title, file.FileName, stream, file.ContentType, file.Length);
        var result = await _mediator.Send(command);
        
        return SuccessResponse(result, "Document successfully uploaded and indexed into the vector DB.");
    }

    [HttpGet("search")]
    public async Task<IActionResult> Search([FromQuery] string query, [FromQuery] int limit = 3)
    {
        if (string.IsNullOrEmpty(query))
        {
            return ErrorResponse("Search query cannot be empty.");
        }

        var search = new SearchKnowledgeQuery(query, limit);
        var result = await _mediator.Send(search);
        
        return SuccessResponse(result, "Semantic search results retrieved.");
    }
}
