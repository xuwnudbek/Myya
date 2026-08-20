using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Myya.Api.DTOs.Projects;
using Myya.Api.Services.Interfaces;

namespace Myya.Api.Controllers;

[ApiController]
[Route("api/projects")]
[Authorize]
public sealed class ProjectController : ControllerBase
{
    private readonly IProjectService _projectService;

    public ProjectController(IProjectService projectService)
    {
        _projectService = projectService;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
    {
        try
        {
            var userId = GetUserId();
            var projects = await _projectService.GetAllAsync(userId, cancellationToken);
            return Ok(projects);
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "Failed to retrieve projects.", error = ex.Message });
        }
    }

    [HttpGet("{projectId:guid}")]
    public async Task<IActionResult> GetById(Guid projectId, CancellationToken cancellationToken)
    {
        try
        {
            var userId = GetUserId();
            var project = await _projectService.GetByIdAsync(userId, projectId, cancellationToken);
            return project is null ? NotFound() : Ok(project);
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "Failed to retrieve project.", error = ex.Message });
        }
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateProjectDTO request, CancellationToken cancellationToken)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(request.Name))
            {
                return BadRequest(new { message = "Project name is required." });
            }

            var userId = GetUserId();
            var project = await _projectService.CreateAsync(userId, request, cancellationToken);
            return CreatedAtAction(nameof(GetById), new { projectId = project.Id }, project);
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "Failed to create project.", error = ex.Message });
        }
    }

    [HttpPut("{projectId:guid}")]
    public async Task<IActionResult> Update(Guid projectId, [FromBody] UpdateProjectDTO request, CancellationToken cancellationToken)
    {
        try
        {
            var userId = GetUserId();
            var project = await _projectService.UpdateAsync(userId, projectId, request, cancellationToken);
            return project is null ? NotFound() : Ok(project);
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "Failed to update project.", error = ex.Message });
        }
    }

    [HttpDelete("{projectId:guid}")]
    public async Task<IActionResult> Delete(Guid projectId, CancellationToken cancellationToken)
    {
        try
        {
            var userId = GetUserId();
            var deleted = await _projectService.DeleteAsync(userId, projectId, cancellationToken);
            return deleted ? NoContent() : NotFound();
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "Failed to delete project.", error = ex.Message });
        }
    }

    [HttpPost("{projectId:guid}/openapi")]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> UploadOpenApi(Guid projectId, IFormFile file, [FromForm] string? baseUrl, [FromForm] string? rules, CancellationToken cancellationToken)
    {
        try
        {
            var userId = GetUserId();
            var result = await _projectService.UploadOpenApiAsync(userId, projectId, file, baseUrl, rules, cancellationToken);
            return Ok(result);
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new { message = "Project not found." });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "Failed to upload OpenAPI file.", error = ex.Message });
        }
    }

    [HttpPut("{projectId:guid}/openapi")]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> ReplaceOpenApi(Guid projectId, IFormFile file, [FromForm] string? baseUrl, [FromForm] string? rules, CancellationToken cancellationToken)
    {
        try
        {
            var userId = GetUserId();
            var result = await _projectService.UploadOpenApiAsync(userId, projectId, file, baseUrl, rules, cancellationToken);
            return Ok(result);
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new { message = "Project not found." });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "Failed to replace OpenAPI file.", error = ex.Message });
        }
    }

    [HttpGet("{projectId:guid}/endpoints")]
    public async Task<IActionResult> GetEndpoints(Guid projectId, CancellationToken cancellationToken)
    {
        try
        {
            var userId = GetUserId();
            var endpoints = await _projectService.GetEndpointsAsync(userId, projectId, cancellationToken);
            return Ok(endpoints);
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "Failed to retrieve endpoints.", error = ex.Message });
        }
    }

    private Guid GetUserId()
    {
        var claim = User.FindFirst("sub")?.Value;
        return Guid.Parse(claim ?? throw new InvalidOperationException("Missing user identity."));
    }
}
