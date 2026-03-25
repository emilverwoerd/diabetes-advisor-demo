using DiabetesAdvisor.Domain.Entities;
using DiabetesAdvisor.Domain.Interfaces;
using ModelContextProtocol.Server;
using System.ComponentModel;

namespace DiabetesAdvisor.Infrastructure.Mcp
{
    [McpServerToolType()]
    public static class DiabetesAnalyzerTools
    {
        private const string UserId = "default-user";

        [McpServerTool, Description("Get glucose entries for a user within a date range.")]
        public static async Task<IEnumerable<GlucoseEntry>> GetGlucoseEntries(
            IGlucoseRepository glucoseRepository)
        {
            var entries = await glucoseRepository.GetRangeAsync(UserId, DateTime.UtcNow.AddDays(-14), DateTime.UtcNow);
            return entries;
        }

        [McpServerTool, Description("Get the latest glucose entry for a user.")]
        public static async Task<GlucoseEntry?> GetLatestGlucoseEntry(
            IGlucoseRepository glucoseRepository)
        {
            var entry = await glucoseRepository.GetLatestAsync(UserId);
            return entry;
        }

        [McpServerTool, Description("Get treatments for a user within a date range.")]
        public static async Task<IEnumerable<Treatment>> GetTreatments(
            ITreatmentRepository treatmentRepository)
        {
            var treatments = await treatmentRepository.GetRangeAsync(UserId, DateTime.UtcNow.AddDays(-14), DateTime.UtcNow);
            return treatments;
        }

        [McpServerTool, Description("Get the latest user profile.")]
        public static async Task<UserProfile?> GetUserProfile(
            IUserProfileRepository userProfileRepository)
        {
            var profile = await userProfileRepository.GetLatestAsync(UserId);
            return profile;
        }
    }
}
