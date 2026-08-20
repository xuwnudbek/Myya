using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Moq;
using Myya.Api.Data;
using Myya.Api.Models;
using Myya.Api.Services;
using Myya.Api.Services.Interfaces;
using Xunit;

namespace Myya.Api.Tests;

public sealed class ProjectAuthorizationTests
{
    [Fact]
    public async Task GetByIdAsync_ShouldNotReturnAnotherUsersProject()
    {
        var ownerId = Guid.NewGuid();
        var otherUserId = Guid.NewGuid();
        var projectId = Guid.NewGuid();
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        await using var dbContext = new ApplicationDbContext(options);
        dbContext.Projects.Add(new Project
        {
            Id = projectId,
            OwnerId = ownerId,
            Name = "Owner project"
        });
        await dbContext.SaveChangesAsync();

        var service = new ProjectService(dbContext, Mock.Of<IFileStorageService>());

        var result = await service.GetByIdAsync(otherUserId, projectId);

        result.Should().BeNull();
    }
}
