using Forum.Application.Abstractions;
using Forum.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Forum.Web.Controllers;

public class QuestionController(
    IQuestionService questionService,
    IAnswerService answerService,
    IForumUserResolver forumUserResolver) : Controller
{
    [AllowAnonymous]
    public async Task<IActionResult> Details(int id)
    {
        var dto = await questionService.GetQuestionDetailsAsync(id);
        if (dto == null)
            return NotFound();

        int? currentUserId = null;
        if (User.Identity?.IsAuthenticated == true && User.Identity.Name is { } email)
        {
            var u = await forumUserResolver.GetOrCreateAsync(email);
            currentUserId = u.UserId;
        }

        var model = new QuestionDetailsViewModel
        {
            QuestionId = dto.QuestionId,
            AuthorUserId = dto.AuthorUserId,
            AcceptedAnswerId = dto.AcceptedAnswerId,
            CurrentUserForumUserId = currentUserId,
            Title = dto.Title,
            Description = dto.Description,
            CategoryName = dto.CategoryName,
            AuthorName = dto.AuthorName,
            CreatedAt = dto.CreatedAt,
            UpdatedAt = dto.UpdatedAt,
            ViewCount = dto.ViewCount,
            QuestionScore = dto.QuestionScore,
            TagNames = dto.TagNames,
            Answers = dto.Answers.Select(a => new AnswerViewModel
            {
                AnswerId = a.AnswerId,
                AuthorUserId = a.AuthorUserId,
                Content = a.Content,
                AuthorName = a.AuthorName,
                CreatedAt = a.CreatedAt,
                UpdatedAt = a.UpdatedAt,
                Score = a.Score,
                IsAccepted = a.IsAccepted,
                Comments = a.Comments
            }).ToList()
        };
        return View(model);
    }

    [Authorize]
    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var dto = await questionService.GetCreatePageDataAsync();
        var model = new QuestionCreateViewModel
        {
            Categories = dto.Categories.Select(c => new SelectListItem { Value = c.Value, Text = c.Text }),
            Tags = dto.Tags.Select(t => new SelectListItem { Value = t.Value, Text = t.Text })
        };
        return View(model);
    }

    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(QuestionCreateViewModel model)
    {
        if (!ModelState.IsValid)
        {
            var dto = await questionService.GetCreatePageDataAsync();
            model.Categories = dto.Categories.Select(c => new SelectListItem { Value = c.Value, Text = c.Text });
            model.Tags = dto.Tags.Select(t => new SelectListItem { Value = t.Value, Text = t.Text });
            return View(model);
        }

        var email = User.Identity?.Name;
        if (string.IsNullOrEmpty(email))
            return Challenge();

        var newTagNames = (model.NewTags ?? string.Empty)
            .Split(',', StringSplitOptions.RemoveEmptyEntries)
            .Select(t => t.Trim());

        await questionService.CreateQuestionAsync(
            email,
            model.Title,
            model.Description,
            model.CategoryId,
            model.SelectedTagIds ?? new List<int>(),
            newTagNames);

        return RedirectToAction("Index", "Home");
    }

    [Authorize]
    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var email = User.Identity?.Name;
        if (string.IsNullOrEmpty(email))
            return Challenge();

        var dto = await questionService.GetForEditAsync(id, email);
        if (dto == null)
            return Forbid();

        var model = new QuestionEditViewModel
        {
            QuestionId = dto.QuestionId,
            Title = dto.Title,
            Description = dto.Description,
            CategoryId = dto.CategoryId,
            SelectedTagIds = dto.SelectedTagIds,
            Categories = dto.Categories.Select(c => new SelectListItem { Value = c.Value, Text = c.Text }),
            Tags = dto.Tags.Select(t => new SelectListItem
            {
                Value = t.Value,
                Text = t.Text,
                Selected = int.TryParse(t.Value, out var tid) && dto.SelectedTagIds.Contains(tid)
            })
        };
        return View(model);
    }

    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(QuestionEditViewModel model)
    {
        if (!ModelState.IsValid)
        {
            var page = await questionService.GetCreatePageDataAsync();
            model.Categories = page.Categories.Select(c => new SelectListItem { Value = c.Value, Text = c.Text });
            model.Tags = page.Tags.Select(t => new SelectListItem
            {
                Value = t.Value,
                Text = t.Text,
                Selected = int.TryParse(t.Value, out var tid) && (model.SelectedTagIds?.Contains(tid) ?? false)
            });
            return View(model);
        }

        var email = User.Identity?.Name;
        if (string.IsNullOrEmpty(email))
            return Challenge();

        try
        {
            var newTagNames = (model.NewTags ?? string.Empty)
                .Split(',', StringSplitOptions.RemoveEmptyEntries)
                .Select(t => t.Trim());

            await questionService.UpdateQuestionAsync(
                email,
                model.QuestionId,
                model.Title,
                model.Description,
                model.CategoryId,
                model.SelectedTagIds ?? [],
                newTagNames);
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }

        return RedirectToAction(nameof(Details), new { id = model.QuestionId });
    }

    [Authorize]
    [HttpGet]
    public IActionResult Delete(int id) => View(new QuestionDeleteViewModel { QuestionId = id });

    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int questionId)
    {
        var email = User.Identity?.Name;
        if (string.IsNullOrEmpty(email))
            return Challenge();

        try
        {
            await questionService.DeleteQuestionAsync(email, questionId);
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }

        return RedirectToAction("Index", "Home");
    }

    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddAnswer(AnswerInputModel model)
    {
        var email = User.Identity?.Name;
        if (string.IsNullOrEmpty(email))
            return Challenge();

        if (string.IsNullOrWhiteSpace(model?.Content))
        {
            TempData["AnswerError"] = "Answer content is required.";
            return RedirectToAction(nameof(Details), new { id = model!.QuestionId });
        }

        await answerService.AddAnswerAsync(model.QuestionId, email, model.Content);
        return RedirectToAction(nameof(Details), new { id = model.QuestionId });
    }

    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AcceptAnswer(int questionId, int answerId)
    {
        var email = User.Identity?.Name;
        if (string.IsNullOrEmpty(email))
            return Challenge();

        try
        {
            await questionService.AcceptAnswerAsync(email, questionId, answerId);
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
        catch (InvalidOperationException ex)
        {
            TempData["AnswerError"] = ex.Message;
        }

        return RedirectToAction(nameof(Details), new { id = questionId });
    }
}
