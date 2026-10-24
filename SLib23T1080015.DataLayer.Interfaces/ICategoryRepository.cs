using SLib23T1080015.Models.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SLib23T1080015.DataLayer.Interfaces
{
    /// <summary>
    /// Các phép xử lý dữ liệu trên bảng Categories (thể loại).
    /// </summary>
    public interface ICategoryRepository : ICommonRepository<Category>
    {
    }
}
