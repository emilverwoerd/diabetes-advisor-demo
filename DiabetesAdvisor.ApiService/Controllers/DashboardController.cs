using DiabetesAdvisor.Application.UseCases.Dashboard;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace DiabetesAdvisor.ApiService.Controllers;

[ApiController]
[Route("api/[controller]")]
public class DashboardController(IMediator mediator) : ControllerBase
{
    [HttpGet("{userId}")]
    public async Task<IActionResult> GetDashboardData(string userId)
    {
        var result = await mediator.Send(new GetDashboardDataQuery(userId));
        return Ok(result);
    }
}
