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
    public class ProjectsController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly UserManager<User> _userManager;

        public ProjectsController(AppDbContext context, UserManager<User> userManager)
        {
            _context = context;
            _userManager = userManager;
        }


        [HttpGet]
        public async Task<ActionResult<IEnumerable<ProjectDto>>> GetProjects()
        {
            var userId = _userManager.GetUserId(User);
            var projects = await _context.Projects
                                         .Where(p => p.UserId == userId)
                                         .Include(p => p.Tasks)
                                         .ToListAsync();

            var projectDTOs = projects.Select(p => new ProjectDto
            {
                Id = p.Id,
                Title = p.Title,
                Description = p.Description,

                Tasks = p.Tasks.Select(t => new TaskDto
                {
                    Id = t.Id,
                    Title = t.Title,
                    Description = t.Description,
                    Status = t.Status,
                    ProjectId = t.ProjectId
                }).ToList()
            }).ToList();

            return projectDTOs;
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<Project>> GetProject(int id)
        {
            var userId = _userManager.GetUserId(User);
            var project = await _context.Projects.Include(p => p.Tasks).FirstOrDefaultAsync(p => p.Id == id && p.UserId == userId);

            if (project == null)
            {
                return NotFound();
            }

            return project;
        }
        [HttpGet("checkUserId")]
        public IActionResult CheckUserId()
        {

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userId))
            {

                return NotFound("UserId claim not found for the authenticated user.");
            }
            else
            {

                return Ok($"UserId found: {userId}");
            }
        }

        [HttpPost]
        public async Task<ActionResult<Project>> CreateProject(ProjectDto projectDto)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }


            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);


            var project = new Project
            {
                Title = projectDto.Title,
                Description = projectDto.Description,
                UserId = userId
            };


            _context.Projects.Add(project);
            await _context.SaveChangesAsync();
            var projectDtoResponse = new ProjectDto
            {
                Title = project.Title,
                Description = project.Description,

            };

            return CreatedAtAction(nameof(GetProject), new { id = project.Id }, projectDtoResponse);
        }


        [HttpPut("{id}")]
        public async Task<IActionResult> PutProject(int id, ProjectDto projectDto)
        {
            if (id != projectDto.Id)
            {
                return BadRequest();
            }

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);


            var existingProject = await _context.Projects.FindAsync(id);

            if (existingProject == null)
            {
                return NotFound();
            }

            if (existingProject.UserId != userId)
            {
                return Unauthorized();
            }


            existingProject.Title = projectDto.Title;
            existingProject.Description = projectDto.Description;


            _context.Entry(existingProject).Property(p => p.Title).IsModified = true;
            _context.Entry(existingProject).Property(p => p.Description).IsModified = true;

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!ProjectExists(id))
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
        public async Task<IActionResult> DeleteProject(int id)
        {
            var userId = _userManager.GetUserId(User);
            var project = await _context.Projects.FindAsync(id);
            if (project == null || project.UserId != userId)
            {
                return NotFound();
            }

            _context.Projects.Remove(project);
            await _context.SaveChangesAsync();

            return NoContent();
        }

        private bool ProjectExists(int id)
        {
            return _context.Projects.Any(e => e.Id == id);
        }
        [HttpGet("search")]
        public async Task<ActionResult<IEnumerable<Project>>> SearchProjects([FromQuery] string searchTerm)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userId))
            {
                return Forbid("UserId claim not found.");
            }

            var projects = await _context.Projects
                .Where(p => p.UserId == userId && p.Title.Contains(searchTerm))
                .ToListAsync();

            return Ok(projects);
        }
    }
}
