using DiabetesAdvisor.Application.Dtos;
using DiabetesAdvisor.Domain.Interfaces;
using MediatR;

namespace DiabetesAdvisor.Application.UseCases.Dashboard;

public record GetDashboardDataQuery(string UserId) : IRequest<DashboardDataDto>;

public class GetDashboardDataQueryHandler(
    IGlucoseRepository glucoseRepository,
    ITreatmentRepository treatmentRepository) : IRequestHandler<GetDashboardDataQuery, DashboardDataDto>
{
    public async Task<DashboardDataDto> Handle(GetDashboardDataQuery request, CancellationToken cancellationToken)
    {
        var end = DateTime.UtcNow;
        var start = end.AddDays(-14);

        var glucoseTask = glucoseRepository.GetRangeAsync(request.UserId, start, end);
        var treatmentTask = treatmentRepository.GetRangeAsync(request.UserId, start, end);

        await Task.WhenAll(glucoseTask, treatmentTask);

        return new DashboardDataDto
        {
            GlucoseEntries = await glucoseTask,
            Treatments = await treatmentTask
        };
    }
}
