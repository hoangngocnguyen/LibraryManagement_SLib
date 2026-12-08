using SLib23T1080015.DataLayer.Interfaces;
using SLib23T1080015.Models.DTOs;

namespace SLib23T1080015.BusinessLayer;

public class HomeDashboardService(IHomeDashboardRepository repository)
{
    public Task<HomeDashboardDto> GetDashboardAsync()
        => repository.GetDashboardAsync();
}
