using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;

namespace SLib23T1080015.WebApp.Controllers
{
    [Route("[controller]")]
    public class BorrowingController : Controller
    {
        private readonly ILogger<BorrowingController> _logger;

        public BorrowingController(ILogger<BorrowingController> logger)
        {
            _logger = logger;
        }

        public IActionResult Index()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View("Error!");
        }
    }
}