using DiabetesAdvisor.Domain.Entities;

namespace DiabetesAdvisor.Application.Dtos;

public class DashboardDataDto
{
    public IEnumerable<GlucoseEntry> GlucoseEntries { get; set; } = new List<GlucoseEntry>();
    public IEnumerable<Treatment> Treatments { get; set; } = new List<Treatment>();
}
