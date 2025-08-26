using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using TaskManagementAPI.Data;
using TaskManagementAPI.DTOs;
using TaskManagementAPI.Models;
using Task = TaskManagementAPI.Models.Task;

namespace TaskManagementAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class TasksController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly UserManager<User> _userManager;

        public TasksController(AppDbContext context, UserManager<User> userManager)
        {
            _context = context;
            _userManager = userManager;
        }



        [HttpGet]
        public async Task<ActionResult<IEnumerable<TaskDto>>> GetTasks()
        {
            var userId = _userManager.GetUserId(User);
            var tasks = await _context.Tasks
                                      .Include(t => t.Project)
                                      .Where(t => t.Project.UserId == userId)
                                      .ToListAsync();

            var taskDTOs = tasks.Select(t => new TaskDto
            {
                Id = t.Id,
                Title = t.Title,
                Description = t.Description,
                Status = t.Status,
                ProjectId = t.ProjectId
            });

            return Ok(taskDTOs);
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<TaskDto>> GetTask(int id)
        {
            var userId = _userManager.GetUserId(User);
            var task = await _context.Tasks
                                     .Include(t => t.Project)
                                     .FirstOrDefaultAsync(t => t.Id == id && t.Project.UserId == userId);

            if (task == null)
            {
                return NotFound();
            }

            var taskDTO = new TaskDto
            {
                Id = task.Id,
                Title = task.Title,
                Description = task.Description,
                Status = task.Status,
                ProjectId = task.ProjectId
            };

            return Ok(taskDTO);
        }

        [HttpPost]
        public async Task<ActionResult<TaskDto>> PostTask(TaskDto taskDTO)
        {
            var userId = _userManager.GetUserId(User);
            var project = await _context.Projects.FindAsync(taskDTO.ProjectId);

            if (project == null || project.UserId != userId)
            {
                return Unauthorized();
            }

            var task = new Task
            {
                Title = taskDTO.Title,
                Description = taskDTO.Description,
                Status = taskDTO.Status,
                ProjectId = taskDTO.ProjectId
            };

            _context.Tasks.Add(task);
            await _context.SaveChangesAsync();

            taskDTO.Id = task.Id;

            return CreatedAtAction(nameof(GetTask), new { id = task.Id }, taskDTO);
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> PutTask(int id, TaskDto taskDTO)
        {
            if (id != taskDTO.Id)
            {
                return BadRequest();
            }

            var userId = _userManager.GetUserId(User);
            var task = await _context.Tasks
                                     .Include(t => t.Project)
                                     .FirstOrDefaultAsync(t => t.Id == id);

            if (task == null || task.Project.UserId != userId)
            {
                return Unauthorized();
            }

            task.Title = taskDTO.Title;
            task.Description = taskDTO.Description;
            task.Status = taskDTO.Status;
            task.ProjectId = taskDTO.ProjectId;

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!TaskExists(id))
                {
                    return NotFound();
                }
                else
                {
                    throw;
                }
            }

            return NoContent();
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteTask(int id)
        {
            var userId = _userManager.GetUserId(User);
            var task = await _context.Tasks
                                     .Include(t => t.Project)
                                     .FirstOrDefaultAsync(t => t.Id == id);

            if (task == null || task.Project.UserId != userId)
            {
                return NotFound();
            }

            _context.Tasks.Remove(task);
            await _context.SaveChangesAsync();

            return NoContent();
        }

        private bool TaskExists(int id)
        {
            return _context.Tasks.Any(e => e.Id == id);
        }
        [HttpGet("{projectId}/tasks")]
        public async Task<ActionResult<IEnumerable<Task>>> GetTasksByStatus(int projectId, [FromQuery] CustomTaskStatus status)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userId))
            {
                return Forbid("UserId claim not found.");
            }

            var project = await _context.Projects
                .Include(p => p.Tasks)
                .FirstOrDefaultAsync(p => p.Id == projectId && p.UserId == userId);

            if (project == null)
            {
                return NotFound("Project not found.");
            }

            var tasks = project.Tasks.Where(t => t.Status == status);

            return Ok(tasks);
        }
    }
}
