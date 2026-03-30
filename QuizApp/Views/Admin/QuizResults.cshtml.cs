using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Logging;

namespace QuizApp.Views.Admin
{
    public class QuizResults : PageModel
    {
        private readonly ILogger<QuizResults> _logger;

        public QuizResults(ILogger<QuizResults> logger)
        {
            _logger = logger;
        }

        public void OnGet()
        {
        }
    }
}