using SLib23T1080015.Models.DTOs;

namespace SLib23T1080015.DataLayer.Interfaces;

public interface IHomeDashboardRepository
{
    Task<HomeDashboardDto> GetDashboardAsync();
}
