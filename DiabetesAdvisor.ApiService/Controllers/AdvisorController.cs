using DiabetesAdvisor.Application.UseCases.Advisor;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace DiabetesAdvisor.ApiService.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AdvisorController(IMediator mediator) : ControllerBase
{
    [HttpPost("ask")]
    public async Task<IActionResult> AskAdvisor([FromBody] AskAdvisorRequest request)
    {
        var result = await mediator.Send(new AskAdvisorCommand(request.Query, request.AgentType));
        return Ok(new { response = result });
    }
}

public record AskAdvisorRequest(string Query, AgentType AgentType = AgentType.TreatmentOptimization);
