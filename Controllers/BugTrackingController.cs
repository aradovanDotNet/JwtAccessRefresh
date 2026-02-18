using JwtAccessRefresh.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace JwtAccessRefresh.Controllers;

/// <summary>
/// Protected bug-tracking CRUD API.
/// All endpoints require a valid JWT access token.
/// Mirrors Spring Boot's IssueController at /bugtracking/*.
/// </summary>
[ApiController]
[Route("bugtracking")]
[Authorize]
public class BugTrackingController : ControllerBase
{
    // In-memory bug list — pre-seeded with one entry, same as in the Spring Boot app
    private static readonly List<Bug> BugList = new()
    {
        new Bug { Id = 1, IssueName = "First", IssueMessage = "Bug" }
    };

    private static long _nextId = 2;
    private static readonly object Lock = new();

    /// <summary>GET /bugtracking — returns all bugs.</summary>
    [HttpGet]
    public IActionResult GetBugs()
        => Ok(BugList);

    /// <summary>GET /bugtracking/{id} — returns a single bug by ID.</summary>
    [HttpGet("{id:long}")]
    public IActionResult GetBugById(long id)
    {
        var bug = BugList.FirstOrDefault(b => b.Id == id);
        return bug is null ? NotFound(new { message = $"Bug {id} not found." }) : Ok(bug);
    }

    /// <summary>POST /bugtracking — adds a new bug.</summary>
    [HttpPost]
    public IActionResult AddBug([FromBody] Bug bug)
    {
        lock (Lock)
        {
            bug.Id = _nextId++;
            BugList.Add(bug);
        }
        Console.WriteLine("Issue added");
        return CreatedAtAction(nameof(GetBugById), new { id = bug.Id }, bug);
    }

    /// <summary>PUT /bugtracking/{id} — updates an existing bug.</summary>
    [HttpPut("{id:long}")]
    public IActionResult UpdateBug(long id, [FromBody] Bug updated)
    {
        var bug = BugList.FirstOrDefault(b => b.Id == id);
        if (bug is null)
            return NotFound(new { message = $"Bug {id} not found." });

        bug.IssueName = updated.IssueName;
        bug.IssueMessage = updated.IssueMessage;
        return NoContent();
    }

    /// <summary>DELETE /bugtracking/{id} — removes a bug.</summary>
    [HttpDelete("{id:long}")]
    public IActionResult DeleteBug(long id)
    {
        lock (Lock)
        {
            var removed = BugList.RemoveAll(b => b.Id == id);
            return removed > 0
                ? NoContent()
                : NotFound(new { message = $"Bug {id} not found." });
        }
    }
}
