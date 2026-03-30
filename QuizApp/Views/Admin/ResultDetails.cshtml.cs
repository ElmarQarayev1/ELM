using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Logging;

namespace QuizApp.Views.Admin
{
    public class ResultDetails : PageModel
    {
        private readonly ILogger<ResultDetails> _logger;

        public ResultDetails(ILogger<ResultDetails> logger)
        {
            _logger = logger;
        }

        public void OnGet()
        {
        }
    }
}