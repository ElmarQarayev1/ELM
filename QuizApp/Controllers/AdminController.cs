using System;
using System.Linq;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuizApp.Data;
using QuizApp.Models.ViewModels;

namespace QuizApp.Controllers
{
    [Authorize(Roles = "SuperAdmin")]
    public class AdminController : Controller
    {
        private readonly AppDbContext _context;

        public AdminController(AppDbContext context)
        {
            _context = context;
        }

        public IActionResult QuizResults()
        {
            var results = _context.UserQuizResults
                .Include(r => r.User)
                .Include(r => r.Quiz)
                    .ThenInclude(q => q.QuizQuestions)
                .OrderByDescending(r => r.CompletedAt)
                .Select(r => new UserQuizResultViewModel
                {
                    Id = r.Id,
                    UserName = r.User.UserName,
                    FullName = r.User.FullName,
                    QuizTitle = r.Quiz.Title,
                    Score = r.Score,
                    TotalQuestions = r.Quiz.QuizQuestions.Count,
                    Percentage = r.Quiz.QuizQuestions.Count > 0 
                        ? Math.Round((double)r.Score / r.Quiz.QuizQuestions.Count * 100, 2) 
                        : 0,
                    CompletedAt = r.CompletedAt
                })
                .ToList();

            var totalUsers = _context.Users.Count();
            var totalQuizzes = _context.UserQuizResults.Count();
            var avgScore = results.Any() ? Math.Round(results.Average(r => r.Percentage), 2) : 0;

            var model = new AdminDashboardViewModel
            {
                Results = results,
                TotalUsers = totalUsers,
                TotalQuizzesTaken = totalQuizzes,
                AverageScore = avgScore
            };

            return View(model);
        }

        // DELETE metodu - Nəticəni silmək üçün
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult DeleteResult(int id)
        {
            try
            {
                var result = _context.UserQuizResults.Find(id);
                
                if (result == null)
                {
                    return Json(new { success = false, message = "Nəticə tapılmadı" });
                }

                _context.UserQuizResults.Remove(result);
                _context.SaveChanges();
                
                return Json(new { success = true, message = "Nəticə uğurla silindi" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Xəta: " + ex.Message });
            }
        }

        public IActionResult UserResults(string userId)
        {
            var results = _context.UserQuizResults
                .Include(r => r.User)
                .Include(r => r.Quiz)
                    .ThenInclude(q => q.QuizQuestions)
                .Where(r => r.UserId == userId)
                .OrderByDescending(r => r.CompletedAt)
                .Select(r => new UserQuizResultViewModel
                {
                    Id = r.Id,
                    UserName = r.User.UserName,
                    FullName = r.User.FullName,
                    QuizTitle = r.Quiz.Title,
                    Score = r.Score,
                    TotalQuestions = r.Quiz.QuizQuestions.Count,
                    Percentage = r.Quiz.QuizQuestions.Count > 0 
                        ? Math.Round((double)r.Score / r.Quiz.QuizQuestions.Count * 100, 2) 
                        : 0,
                    CompletedAt = r.CompletedAt
                })
                .ToList();

            ViewBag.UserName = results.FirstOrDefault()?.FullName ?? "İstifadəçi";
            
            return View("UserResults", results);
        }

        public IActionResult QuizResultsByQuiz(int quizId)
        {
            var quiz = _context.Quizzes.Find(quizId);
            if (quiz == null) return NotFound();

            var results = _context.UserQuizResults
                .Include(r => r.User)
                .Include(r => r.Quiz)
                    .ThenInclude(q => q.QuizQuestions)
                .Where(r => r.QuizId == quizId)
                .OrderByDescending(r => r.Score)
                .Select(r => new UserQuizResultViewModel
                {
                    Id = r.Id,
                    UserName = r.User.UserName,
                    FullName = r.User.FullName,
                    QuizTitle = r.Quiz.Title,
                    Score = r.Score,
                    TotalQuestions = r.Quiz.QuizQuestions.Count,
                    Percentage = r.Quiz.QuizQuestions.Count > 0 
                        ? Math.Round((double)r.Score / r.Quiz.QuizQuestions.Count * 100, 2) 
                        : 0,
                    CompletedAt = r.CompletedAt
                })
                .ToList();

            ViewBag.QuizTitle = quiz.Title;
            
            return View("QuizSpecificResults", results);
        }

        public IActionResult ResultDetails(int id)
        {
            var result = _context.UserQuizResults
                .Include(r => r.User)
                .Include(r => r.Quiz)
                    .ThenInclude(q => q.QuizQuestions)
                .FirstOrDefault(r => r.Id == id);

            if (result == null) return NotFound();

            if (string.IsNullOrEmpty(result.AnswersJson))
            {
                var simpleModel = new QuizResultDetailsViewModel
                {
                    UserName = result.User.UserName,
                    FullName = result.User.FullName,
                    QuizTitle = result.Quiz.Title,
                    Score = result.Score,
                    TotalQuestions = result.Quiz.QuizQuestions.Count,
                    Percentage = result.Quiz.QuizQuestions.Count > 0 
                        ? Math.Round((double)result.Score / result.Quiz.QuizQuestions.Count * 100, 2) 
                        : 0,
                    CompletedAt = result.CompletedAt,
                    DetailedAnswers = new List<DetailedAnswerRecord>(),
                    IsOldResult = true
                };
                
                return View(simpleModel);
            }

            List<DetailedAnswerRecord> answers;
            try
            {
                answers = JsonSerializer.Deserialize<List<DetailedAnswerRecord>>(result.AnswersJson) 
                          ?? new List<DetailedAnswerRecord>();
            }
            catch
            {
                answers = new List<DetailedAnswerRecord>();
            }

            var model = new QuizResultDetailsViewModel
            {
                UserName = result.User.UserName,
                FullName = result.User.FullName,
                QuizTitle = result.Quiz.Title,
                Score = result.Score,
                TotalQuestions = answers.Count > 0 ? answers.Count : result.Quiz.QuizQuestions.Count,
                Percentage = answers.Count > 0 
                    ? Math.Round((double)result.Score / answers.Count * 100, 2) 
                    : 0,
                CompletedAt = result.CompletedAt,
                DetailedAnswers = answers,
                IsOldResult = false
            };

            return View(model);
        }

        // ViewModel class-lar
        public class QuizResultDetailsViewModel
        {
            public string UserName { get; set; }
            public string FullName { get; set; }
            public string QuizTitle { get; set; }
            public int Score { get; set; }
            public int TotalQuestions { get; set; }
            public double Percentage { get; set; }
            public DateTime CompletedAt { get; set; }
            public List<DetailedAnswerRecord> DetailedAnswers { get; set; }
            public bool IsOldResult { get; set; }
        }

        public class DetailedAnswerRecord
        {
            public int QuestionId { get; set; }
            public string QuestionText { get; set; }
            public int SelectedAnswerId { get; set; }
            public string SelectedAnswerText { get; set; }
            public int CorrectAnswerId { get; set; }
            public string CorrectAnswerText { get; set; }
            public bool IsCorrect { get; set; }
            public List<AnswerInfo> AllAnswers { get; set; }
        }

        public class AnswerInfo
        {
            public int Id { get; set; }
            public string Text { get; set; }
            public bool IsCorrect { get; set; }
        }
    }
}