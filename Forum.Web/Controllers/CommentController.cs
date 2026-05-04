using Forum.Application.Abstractions;
using Forum.Domain.Repositories;
using Forum.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Forum.Web.Controllers;

[Authorize]
public class CommentController(ICommentService commentService, IUnitOfWork unitOfWork) : Controller
{
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Add(CommentInputModel model)
    {
        var email = User.Identity?.Name;
        if (string.IsNullOrEmpty(email))
            return Challenge();

        if (string.IsNullOrWhiteSpace(model.Content))
        {
            TempData["CommentError"] = "Comment is required.";
            return RedirectToAction("Details", "Question", new { id = model.QuestionId });
        }

        try
        {
            await commentService.AddCommentAsync(model.AnswerId, email, model.Content, model.ParentCommentId);
        }
        catch (InvalidOperationException ex)
        {
            TempData["CommentError"] = ex.Message;
        }

        return RedirectToAction("Details", "Question", new { id = model.QuestionId });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var email = User.Identity?.Name;
        if (string.IsNullOrEmpty(email))
            return Challenge();

        var comment = await unitOfWork.Comments.Query()
            .Include(c => c.User)
            .Include(c => c.Answer)
            .FirstOrDefaultAsync(c => c.CommentId == id);
        if (comment == null)
            return NotFound();

        if (!string.Equals(comment.User.Email, email, StringComparison.OrdinalIgnoreCase))
            return Forbid();

        return View(new CommentEditViewModel
        {
            CommentId = comment.CommentId,
            AnswerId = comment.AnswerId,
            QuestionId = comment.Answer.QuestionId,
            Content = comment.Content
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(CommentEditViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var email = User.Identity?.Name;
        if (string.IsNullOrEmpty(email))
            return Challenge();

        try
        {
            await commentService.UpdateCommentAsync(email, model.CommentId, model.Content);
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }

        return RedirectToAction("Details", "Question", new { id = model.QuestionId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int commentId, int questionId)
    {
        var email = User.Identity?.Name;
        if (string.IsNullOrEmpty(email))
            return Challenge();

        try
        {
            await commentService.DeleteCommentAsync(email, commentId);
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }

        return RedirectToAction("Details", "Question", new { id = questionId });
    }
}
