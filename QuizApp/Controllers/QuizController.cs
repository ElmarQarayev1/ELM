using System;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using QuizApp.Data;
using QuizApp.Models;
using QuizApp.Models.ViewModels;
using System.Security.Claims;

namespace QuizApp.Controllers
{
    [Authorize]
    public class QuizController:Controller
	{
        private readonly AppDbContext _context;

        public QuizController(AppDbContext context)
        {
            _context = context;
        }

        public IActionResult Edit(int id)
        {
            var quiz = _context.Quizzes.FirstOrDefault(q => q.Id == id);
            if (quiz == null)
            {
                return NotFound();
            }

            var model = new QuizCreateViewModel
            {
                Title = quiz.Title,
                DurationInMinutes=quiz.DurationInMinutes
            };

            return View(model);
        }

        [ValidateAntiForgeryToken]
        [HttpPost]
        public IActionResult Edit(int id, QuizCreateViewModel model)
        {
            

            var quiz = _context.Quizzes.FirstOrDefault(q => q.Id == id);
            if (quiz == null)
            {
                return NotFound();
            }

            quiz.Title = model.Title;
            quiz.DurationInMinutes = model.DurationInMinutes;
            _context.Quizzes.Update(quiz);
            _context.SaveChanges();

            return RedirectToAction("Index");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult DeleteConfirmed(int id)
        {
            var quiz = _context.Quizzes
                .Include(q => q.QuizQuestions)
                .ThenInclude(qq => qq.Question)
                .ThenInclude(q => q.Answers)
                .FirstOrDefault(q => q.Id == id);

            if (quiz == null)
            {
                return NotFound();
            }

            var questions = quiz.QuizQuestions.Select(qq => qq.Question).ToList();

            foreach (var question in questions)
            {
                if (!string.IsNullOrEmpty(question.ImageUrl))
                {
                    var filePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", question.ImageUrl.TrimStart('/'));
                    if (System.IO.File.Exists(filePath))
                    {
                        System.IO.File.Delete(filePath);
                    }
                }

                _context.Answers.RemoveRange(question.Answers);
                _context.Questions.Remove(question);
            }

            _context.QuizQuestions.RemoveRange(quiz.QuizQuestions);
            _context.Quizzes.Remove(quiz);
            _context.SaveChanges();

            return RedirectToAction("Index");
        }


        public IActionResult Index()
        {
            var quizzes = _context.Quizzes.ToList();
            return View(quizzes);
        }

        [HttpGet]
        public IActionResult CreateQuiz()
        {
            var model = new QuizCreateViewModel
            {
                ExistingCatalogs = _context.Catalogs
                    .Select(c => new SelectListItem
                    {
                        Value = c.Id.ToString(),
                        Text = c.Title
                    }).ToList()
            };

            return View(model);
        }

        [ValidateAntiForgeryToken]
        [HttpPost]
        public IActionResult CreateQuiz(QuizCreateViewModel model)
        {
            // Kataloq məlumatlarını yenidən yüklə (xəta olsa göstərmək üçün)
            model.ExistingCatalogs = _context.Catalogs
                .Select(c => new SelectListItem
                {
                    Value = c.Id.ToString(),
                    Text = c.Title
                }).ToList();

            // Əsas məlumatları yoxla
            if (string.IsNullOrWhiteSpace(model.Title))
            {
                ModelState.AddModelError("Title", "Başlıq boş ola bilməz.");
                return View(model);
            }

            if (model.DurationInMinutes <= 0)
            {
                ModelState.AddModelError("DurationInMinutes", "Müddət müsbət olmalıdır.");
                return View(model);
            }

            // CatalogQuestions null ola bilər, yoxlamaq lazımdır
            if (model.CatalogQuestions == null || !model.CatalogQuestions.Any())
            {
                ModelState.AddModelError("", "Ən azı bir kataloqdan sual seçin.");
                return View(model);
            }

            var selectedQuestionIds = new List<int>();
            var errorMessages = new List<string>();

            // Hər kataloq üçün sualları seç
            foreach (var catalogEntry in model.CatalogQuestions)
            {
                int catalogId = catalogEntry.Key;
                var counts = catalogEntry.Value;

                // Bu kataloq üçün heç bir sual seçilməyibsə, keç
                if (counts.Easy == 0 && counts.Medium == 0 && counts.Hard == 0)
                    continue;

                var catalog = _context.Catalogs.Find(catalogId);
                if (catalog == null)
                {
                    errorMessages.Add($"Kataloq tapılmadı (ID: {catalogId})");
                    continue;
                }

                // Asan suallar
                if (counts.Easy > 0)
                {
                    var easyQuestions = _context.Questions
                        .Where(q => q.CatalogId == catalogId && q.Difficulty == QuestionDifficulty.Easy)
                        .OrderBy(x => Guid.NewGuid())
                        .Take(counts.Easy)
                        .Select(q => q.Id)
                        .ToList();

                    if (easyQuestions.Count < counts.Easy)
                    {
                        errorMessages.Add(
                            $"\"{catalog.Title}\" kataloqunda kifayət qədər asan sual yoxdur. " +
                            $"Tələb olunan: {counts.Easy}, Mövcud: {easyQuestions.Count}");
                    }
                    else
                    {
                        selectedQuestionIds.AddRange(easyQuestions);
                    }
                }

                // Orta suallar
                if (counts.Medium > 0)
                {
                    var mediumQuestions = _context.Questions
                        .Where(q => q.CatalogId == catalogId && q.Difficulty == QuestionDifficulty.Medium)
                        .OrderBy(x => Guid.NewGuid())
                        .Take(counts.Medium)
                        .Select(q => q.Id)
                        .ToList();

                    if (mediumQuestions.Count < counts.Medium)
                    {
                        errorMessages.Add(
                            $"\"{catalog.Title}\" kataloqunda kifayət qədər orta sual yoxdur. " +
                            $"Tələb olunan: {counts.Medium}, Mövcud: {mediumQuestions.Count}");
                    }
                    else
                    {
                        selectedQuestionIds.AddRange(mediumQuestions);
                    }
                }

                // Çətin suallar
                if (counts.Hard > 0)
                {
                    var hardQuestions = _context.Questions
                        .Where(q => q.CatalogId == catalogId && q.Difficulty == QuestionDifficulty.Hard)
                        .OrderBy(x => Guid.NewGuid())
                        .Take(counts.Hard)
                        .Select(q => q.Id)
                        .ToList();

                    if (hardQuestions.Count < counts.Hard)
                    {
                        errorMessages.Add(
                            $"\"{catalog.Title}\" kataloqunda kifayət qədər çətin sual yoxdur. " +
                            $"Tələb olunan: {counts.Hard}, Mövcud: {hardQuestions.Count}");
                    }
                    else
                    {
                        selectedQuestionIds.AddRange(hardQuestions);
                    }
                }
            }

            // Xətalar varsa, göstər
            if (errorMessages.Any())
            {
                foreach (var error in errorMessages)
                {
                    ModelState.AddModelError("", error);
                }
                return View(model);
            }

            // Heç bir sual seçilməyibsə
            if (selectedQuestionIds.Count == 0)
            {
                ModelState.AddModelError("", "Ən azı bir sual seçin.");
                return View(model);
            }

            // İmtahan yarat
            var quiz = new Quiz
            {
                Title = model.Title,
                CreatedAt = DateTime.Now,
                DurationInMinutes = model.DurationInMinutes,
                QuizQuestions = selectedQuestionIds.Select(qid => new QuizQuestion
                {
                    QuestionId = qid
                }).ToList()
            };

            _context.Quizzes.Add(quiz);
            _context.SaveChanges();

            TempData["SuccessMessage"] = $"İmtahan uğurla yaradıldı! Ümumi {selectedQuestionIds.Count} sual əlavə edildi.";
            return RedirectToAction("Index");
        }

        public async Task<IActionResult> GetQuestionsByCatalogId(int catalogId)
        {
            var questions = await _context.Questions
                                          .Where(q => q.CatalogId == catalogId)
                                          .ToListAsync();

            return Json(questions);
        }


        public IActionResult TakeQuiz(int id)
        {
            var quizData = _context.Quizzes
                .Include(q => q.QuizQuestions)
                    .ThenInclude(qq => qq.Question)
                        .ThenInclude(qn => qn.Answers)
                .FirstOrDefault(q => q.Id == id);

            if (quizData == null)
                return NotFound();

          
            var distinctQuestions = quizData.QuizQuestions
                .GroupBy(qq => qq.Question.Id)
                .Select(g => g.First())
                .OrderBy(x => Guid.NewGuid())
                .ToList();

            var quizViewModel = new QuizViewModel
            {
                QuizId = quizData.Id,
                Title = quizData.Title,
                DurationInMinutes = quizData.DurationInMinutes,
                Questions = distinctQuestions.Select(qq => new QuestionViewModel
                {
                    QuestionId = qq.Question.Id,
                    Text = qq.Question.Text,
                    Image = qq.Question.ImageUrl,
                    Answers = qq.Question.Answers
                        .Select(a => new AnswerViewModel
                        {
                            AnswerId = a.Id,
                            Text = a.Text
                        }).ToList()
                }).ToList()
            };

            return View(quizViewModel);
        }


     
         // QuizController.cs - CalculateResult metodunu bu kodu ilə əvəz edin

public IActionResult CalculateResult(QuizSubmissionViewModel model)
{
    if (model.Answers == null || model.Answers.Count == 0)
    {
        ModelState.AddModelError("", "Herhangi bir cevap alınamadı!");
        return RedirectToAction("Index");
    }

    int correctAnswers = 0;
    var wrongQuestions = new List<QuestionResultViewModel>();
    var correctQuestions = new List<QuestionResultViewModel>();
    var detailedAnswers = new List<DetailedAnswerRecord>();

    foreach (var answer in model.Answers)
    {
        var question = _context.Questions.Include(q => q.Answers).FirstOrDefault(q => q.Id == answer.QuestionId);
        if (question == null) continue;

        var correct = question.Answers.FirstOrDefault(a => a.IsCorrect);
        var selected = question.Answers.FirstOrDefault(a => a.Id == answer.SelectedAnswerId);
        bool isCorrect = correct != null && selected != null && correct.Id == selected.Id;

        // Detallı cavab məlumatını saxla
        detailedAnswers.Add(new DetailedAnswerRecord
        {
            QuestionId = question.Id,
            QuestionText = question.Text,
            SelectedAnswerId = answer.SelectedAnswerId,
            SelectedAnswerText = selected?.Text,
            CorrectAnswerId = correct?.Id ?? 0,
            CorrectAnswerText = correct?.Text,
            IsCorrect = isCorrect,
            AllAnswers = question.Answers.Select(a => new AnswerInfo
            {
                Id = a.Id,
                Text = a.Text,
                IsCorrect = a.IsCorrect
            }).ToList()
        });

        if (isCorrect)
        {
            correctAnswers++;
            correctQuestions.Add(new QuestionResultViewModel
            {
                QuestionText = question.Text,
                Answers = question.Answers.Select(a => a.Text).ToList(),
                SelectedAnswer = selected?.Text ?? "Seçilməyib",
                CorrectAnswer = correct?.Text ?? "Tapılmadı"
            });
        }
        else
        {
            wrongQuestions.Add(new QuestionResultViewModel
            {
                QuestionText = question.Text,
                Answers = question.Answers.Select(a => a.Text).ToList(),
                SelectedAnswer = selected?.Text ?? "Seçilməyib",
                CorrectAnswer = correct?.Text ?? "Tapılmadı"
            });
        }
    }

    int totalQuestions = model.Answers.Count;
    int wrongAnswers = totalQuestions - correctAnswers;

    // Nəticəni verilənlər bazasına saxla (cavablarla birlikdə)
    var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
    var quizResult = new UserQuizResult
    {
        UserId = userId,
        QuizId = model.QuizId,
        Score = correctAnswers,
        CompletedAt = DateTime.Now,
        AnswersJson = JsonSerializer.Serialize(detailedAnswers) // Cavabları JSON-da saxla
    };
    
    _context.UserQuizResults.Add(quizResult);
    _context.SaveChanges();

    var result = new QuizResultViewModel
    {
        QuizId = model.QuizId,
        CorrectAnswers = correctAnswers,
        WrongAnswers = wrongAnswers,
        TotalQuestions = totalQuestions,
        UserName = User.Identity.Name,
        WrongQuestions = wrongQuestions,
        CorrectQuestions = correctQuestions
    };

    TempData["WrongQuestions"] = JsonSerializer.Serialize(result.WrongQuestions);
    TempData["CorrectQuestions"] = JsonSerializer.Serialize(result.CorrectQuestions);

    return View("Result", result);
}

// Cavab məlumatlarını saxlamaq üçün helper class-lar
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
        public IActionResult ReviewWrongQuestions()
        {
            var wrongQuestionsData = TempData["WrongQuestions"] as string;
            var correctQuestionsData = TempData["CorrectQuestions"] as string;

            var wrongQuestions = !string.IsNullOrEmpty(wrongQuestionsData)
                ? JsonSerializer.Deserialize<List<QuestionResultViewModel>>(wrongQuestionsData)
                : new List<QuestionResultViewModel>();

            var correctQuestions = !string.IsNullOrEmpty(correctQuestionsData)
                ? JsonSerializer.Deserialize<List<QuestionResultViewModel>>(correctQuestionsData)
                : new List<QuestionResultViewModel>();

            var model = new QuizReviewViewModel
            {
                WrongQuestions = wrongQuestions,
                CorrectQuestions = correctQuestions
            };

            return View(model);
        }

        public IActionResult CreateQuestions()
        {
            ViewBag.Catalogs = _context.Catalogs.ToList();
            return View();
        }

        [ValidateAntiForgeryToken]
        [HttpPost]
        public IActionResult CreateQuestions(List<QuestionCreateViewModel> models)
        {
            if (!ModelState.IsValid)
            {
                ViewBag.Catalogs = _context.Catalogs.ToList();
                return View(models);
            }

            foreach (var model in models)
            {
                var catalog = _context.Catalogs.FirstOrDefault(c => c.Id == model.CatalogId);

                if (catalog == null)
                {
                    ModelState.AddModelError("", "Kataloq tapılmadı.");
                    ViewBag.Catalogs = _context.Catalogs.ToList();
                    return View(models);
                }

                string? imageUrl = null;
                if (model.ImageFile != null)
                {
                    var uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot/uploads/questions");
                    if (!Directory.Exists(uploadsFolder))
                        Directory.CreateDirectory(uploadsFolder);

                    var uniqueFileName = Guid.NewGuid().ToString() + "_" + model.ImageFile.FileName;
                    var filePath = Path.Combine(uploadsFolder, uniqueFileName);

                    using (var fileStream = new FileStream(filePath, FileMode.Create))
                    {
                        model.ImageFile.CopyTo(fileStream);
                    }

                    imageUrl = "/uploads/questions/" + uniqueFileName;
                }

                var question = new Question
                {
                    Text = model.Text,
                    CatalogId = catalog.Id,
                    Difficulty = model.Difficulty, // YENİ
                    ImageUrl = imageUrl,
                    Answers = model.Answers.Select(a => new Answer
                    {
                        Text = a.Text,
                        IsCorrect = a.IsCorrect
                    }).ToList()
                };

                _context.Questions.Add(question);
            }

            try
            {
                _context.SaveChanges();
            }
            catch (DbUpdateException ex)
            {
                ModelState.AddModelError("", "Xəta baş verdi: " + ex.Message);
                return View(models);
            }

            return RedirectToAction("CreateQuiz");
        }
        public IActionResult EditQuestion(int id)
        {
            var question = _context.Questions
                .Include(q => q.Answers)
                .Include(q => q.Catalog)
                .FirstOrDefault(q => q.Id == id);

            if (question == null) return NotFound();

            var model = new QuestionEditViewModel
            {
                Id = question.Id,
                Text = question.Text,
                CatalogId = question.CatalogId ?? 0,
                Difficulty = question.Difficulty, // YENİ
                ImageUrl = question.ImageUrl,
                Answers = question.Answers.Select(a => new AnswerEditViewModel
                {
                    Id = a.Id,
                    Text = a.Text,
                    IsCorrect = a.IsCorrect
                }).ToList()
            };

            ViewBag.Catalogs = _context.Catalogs.ToList();
            return View(model);
        }

        [ValidateAntiForgeryToken]
        [HttpPost]
        public IActionResult EditQuestions(QuestionEditViewModel model)
        {
            if (!ModelState.IsValid)
            {
                ViewBag.Catalogs = _context.Catalogs.ToList();
                return View(model);
            }

            var question = _context.Questions
                .Include(q => q.Answers)
                .FirstOrDefault(q => q.Id == model.Id);

            if (question == null) return NotFound();

            question.Text = model.Text;
            question.CatalogId = model.CatalogId;
            question.Difficulty = model.Difficulty; // YENİ

            if (model.DeleteImage && !string.IsNullOrEmpty(question.ImageUrl))
            {
                var oldFilePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", question.ImageUrl.TrimStart('/'));
                if (System.IO.File.Exists(oldFilePath))
                {
                    System.IO.File.Delete(oldFilePath);
                }
                question.ImageUrl = null;
            }
            else if (model.ImageFile != null)
            {
                if (!string.IsNullOrEmpty(question.ImageUrl))
                {
                    var oldFilePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", question.ImageUrl.TrimStart('/'));
                    if (System.IO.File.Exists(oldFilePath))
                    {
                        System.IO.File.Delete(oldFilePath);
                    }
                }

                var uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot/uploads/questions");
                if (!Directory.Exists(uploadsFolder))
                    Directory.CreateDirectory(uploadsFolder);

                var uniqueFileName = Guid.NewGuid().ToString() + "_" + model.ImageFile.FileName;
                var filePath = Path.Combine(uploadsFolder, uniqueFileName);

                using (var fileStream = new FileStream(filePath, FileMode.Create))
                {
                    model.ImageFile.CopyTo(fileStream);
                }

                question.ImageUrl = "/uploads/questions/" + uniqueFileName;
            }

            var existingAnswerIds = question.Answers.Select(a => a.Id).ToList();
            var modelAnswerIds = model.Answers.Where(a => a.Id > 0).Select(a => a.Id).ToList();

            var answersToDelete = question.Answers.Where(a => !modelAnswerIds.Contains(a.Id)).ToList();
            _context.Answers.RemoveRange(answersToDelete);

            foreach (var answerModel in model.Answers)
            {
                if (answerModel.Id > 0)
                {
                    var answer = question.Answers.FirstOrDefault(a => a.Id == answerModel.Id);
                    if (answer != null)
                    {
                        answer.Text = answerModel.Text;
                        answer.IsCorrect = answerModel.IsCorrect;
                    }
                }
                else
                {
                    question.Answers.Add(new Answer
                    {
                        Text = answerModel.Text,
                        IsCorrect = answerModel.IsCorrect,
                        QuestionId = question.Id
                    });
                }
            }

            _context.SaveChanges();
            return RedirectToAction("Details", "Catalog", new { id = question.CatalogId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult DeleteQuestion(int id)
        {
            var question = _context.Questions
                .Include(q => q.Answers)
                .FirstOrDefault(q => q.Id == id);

            if (question == null) return NotFound();

            int catalogId = question.CatalogId ?? 0;

           
            if (!string.IsNullOrEmpty(question.ImageUrl))
            {
                var filePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", question.ImageUrl.TrimStart('/'));
                if (System.IO.File.Exists(filePath))
                {
                    System.IO.File.Delete(filePath);
                }
            }

           
            _context.Answers.RemoveRange(question.Answers);

          
            _context.Questions.Remove(question);
            _context.SaveChanges();

            return RedirectToAction("Details", "Catalog", new { id = catalogId });
        }


    }
}

