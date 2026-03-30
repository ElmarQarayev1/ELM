using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace QuizApp.Models.ViewModels
{
    public class AdminDashboardViewModel
    {
        public List<UserQuizResultViewModel> Results { get; set; } = new();
        public int TotalUsers { get; set; }
        public int TotalQuizzesTaken { get; set; }
        public double AverageScore { get; set; }
    }
}