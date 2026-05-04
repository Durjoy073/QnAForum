using System.Diagnostics;
using Forum.Application.Abstractions;
using Forum.Web.Models;
using Microsoft.AspNetCore.Mvc;

namespace Forum.Web.Controllers;

public class HomeController(
    IQuestionService questionService,
    ICategoryService categoryService,
    ITagService tagService) : Controller
{
    public async Task<IActionResult> Index()
    {
        var questions = await questionService.GetLatestQuestionsAsync();
        var categories = await categoryService.GetAllAsync();
        var tags = await tagService.GetAllAsync();

        var model = new HomeIndexViewModel
        {
            Questions = questions.Select(q => new QuestionListItemViewModel
            {
                QuestionId = q.QuestionId,
                Title = q.Title,
                CategoryId = q.CategoryId,
                CategoryName = q.CategoryName,
                TagIds = q.TagIds,
                CreatedAt = q.CreatedAt,
                AnswerCount = q.AnswerCount,
                ViewCount = q.ViewCount
            }).ToList(),
            Categories = categories,
            Tags = tags
        };
        return View(model);
    }

    public IActionResult Privacy() => View();

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() =>
        View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
}
