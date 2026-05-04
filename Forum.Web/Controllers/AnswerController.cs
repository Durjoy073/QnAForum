using Forum.Application.Abstractions;
using Forum.Domain.Repositories;
using Forum.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Forum.Web.Controllers;

[Authorize]
public class AnswerController(IAnswerService answerService, IUnitOfWork unitOfWork) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var email = User.Identity?.Name;
        if (string.IsNullOrEmpty(email))
            return Challenge();

        var answer = await unitOfWork.Answers.Query()
            .Include(a => a.User)
            .FirstOrDefaultAsync(a => a.AnswerId == id);
        if (answer == null)
            return NotFound();

        if (!string.Equals(answer.User.Email, email, StringComparison.OrdinalIgnoreCase))
            return Forbid();

        return View(new AnswerEditViewModel
        {
            AnswerId = answer.AnswerId,
            QuestionId = answer.QuestionId,
            Content = answer.Content
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(AnswerEditViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var email = User.Identity?.Name;
        if (string.IsNullOrEmpty(email))
            return Challenge();

        try
        {
            await answerService.UpdateAnswerAsync(email, model.AnswerId, model.Content);
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }

        return RedirectToAction("Details", "Question", new { id = model.QuestionId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int answerId, int questionId)
    {
        var email = User.Identity?.Name;
        if (string.IsNullOrEmpty(email))
            return Challenge();

        try
        {
            await answerService.DeleteAnswerAsync(email, answerId);
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }

        return RedirectToAction("Details", "Question", new { id = questionId });
    }
}
