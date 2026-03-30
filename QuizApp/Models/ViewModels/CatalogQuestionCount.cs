using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace QuizApp.Models.ViewModels
{
    public class CatalogQuestionCount
    {
         public int Easy { get; set; } = 0;
        public int Medium { get; set; } = 0;
        public int Hard { get; set; } = 0;
    }
}