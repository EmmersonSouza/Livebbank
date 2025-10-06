using FiancaAluguel.Common.Models;
using FiancaAluguel.Service;
using Livebbank.API.Controllers;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;

namespace FiancaAluguel.Test.Controllers;

public class RealStateAgencyControllerTests
{
    private readonly Mock<IRealStateAgencyService> _mockService;
    private readonly Mock<ILogger<RealStateAgencyController>> _mockLogger;
    private readonly RealStateAgencyController _controller;

    public RealStateAgencyControllerTests()
    {
        _mockService = new Mock<IRealStateAgencyService>();
        _mockLogger = new Mock<ILogger<RealStateAgencyController>>();
        _controller = new RealStateAgencyController(_mockService.Object, _mockLogger.Object);
    }

    #region GetAll Tests

    [Fact]
    public async Task GetAll_Success_ReturnsOkWithAgencies()
    {
        // Arrange
        var agencies = new List<RealStateAgency>
        {
            CreateTestAgency(1),
            CreateTestAgency(2)
        };

        _mockService.Setup(s => s.GetAllAsync()).ReturnsAsync(agencies);

        // Act
        var result = await _controller.GetAll();

        // Assert
        var actionResult = Assert.IsType<ActionResult<ApiResponse<IEnumerable<RealStateAgency>>>>(result);
        var okResult = Assert.IsType<OkObjectResult>(actionResult.Result);
        var response = Assert.IsType<ApiResponse<IEnumerable<RealStateAgency>>>(okResult.Value);

        Assert.True(response.Success);
        Assert.Equal(200, response.StatusCode);
        Assert.Equal("Agencies retrieved successfully", response.Message);
        Assert.NotNull(response.Data);
        Assert.Equal(2, response.Data.Count());
        Assert.Empty(response.Errors);
        Assert.NotNull(response.Metadata);
        Assert.True(response.Metadata.DurationMs >= 0);
    }

    [Fact]
    public async Task GetAll_ServiceThrowsException_Returns500()
    {
        // Arrange
        _mockService.Setup(s => s.GetAllAsync()).ThrowsAsync(new Exception("Database error"));

        // Act
        var result = await _controller.GetAll();

        // Assert
        var actionResult = Assert.IsType<ActionResult<ApiResponse<IEnumerable<RealStateAgency>>>>(result);
        var statusCodeResult = Assert.IsType<ObjectResult>(actionResult.Result);
        Assert.Equal(500, statusCodeResult.StatusCode);

        var response = Assert.IsType<ApiResponse<IEnumerable<RealStateAgency>>>(statusCodeResult.Value);
        Assert.False(response.Success);
        Assert.Equal(500, response.StatusCode);
        Assert.Contains("error occurred", response.Message.ToLower());
        Assert.NotEmpty(response.Errors);
    }

    #endregion

    #region GetById Tests

    [Fact]
    public async Task GetById_Success_ReturnsOkWithAgency()
    {
        // Arrange
        var agency = CreateTestAgency(1);
        _mockService.Setup(s => s.GetByIdAsync(1)).ReturnsAsync(agency);

        // Act
        var result = await _controller.GetById(1);

        // Assert
        var actionResult = Assert.IsType<ActionResult<ApiResponse<RealStateAgency>>>(result);
        var okResult = Assert.IsType<OkObjectResult>(actionResult.Result);
        var response = Assert.IsType<ApiResponse<RealStateAgency>>(okResult.Value);

        Assert.True(response.Success);
        Assert.Equal(200, response.StatusCode);
        Assert.Equal("Agency retrieved successfully", response.Message);
        Assert.NotNull(response.Data);
        Assert.Equal(1, response.Data.Id);
    }

    [Fact]
    public async Task GetById_AgencyNotFound_Returns404()
    {
        // Arrange
        _mockService.Setup(s => s.GetByIdAsync(999)).ReturnsAsync((RealStateAgency?)null);

        // Act
        var result = await _controller.GetById(999);

        // Assert
        var actionResult = Assert.IsType<ActionResult<ApiResponse<RealStateAgency>>>(result);
        var notFoundResult = Assert.IsType<NotFoundObjectResult>(actionResult.Result);
        var response = Assert.IsType<ApiResponse<RealStateAgency>>(notFoundResult.Value);

        Assert.False(response.Success);
        Assert.Equal(404, response.StatusCode);
        Assert.Contains("not found", response.Message.ToLower());
        Assert.Null(response.Data);
    }

    #endregion

    #region GetByUuid Tests

    [Fact]
    public async Task GetByUuid_Success_ReturnsOkWithAgency()
    {
        // Arrange
        var agency = CreateTestAgency(1);
        var uuid = agency.UniqueId;

        _mockService.Setup(s => s.GetByUuidAsync(uuid)).ReturnsAsync(agency);

        // Act
        var result = await _controller.GetByUuid(uuid);

        // Assert
        var actionResult = Assert.IsType<ActionResult<ApiResponse<RealStateAgency>>>(result);
        var okResult = Assert.IsType<OkObjectResult>(actionResult.Result);
        var response = Assert.IsType<ApiResponse<RealStateAgency>>(okResult.Value);

        Assert.True(response.Success);
        Assert.Equal(200, response.StatusCode);
        Assert.Equal("Agency retrieved successfully", response.Message);
        Assert.NotNull(response.Data);
        Assert.Equal(uuid, response.Data.UniqueId);
    }

    [Fact]
    public async Task GetByUuid_AgencyNotFound_Returns404()
    {
        // Arrange
        var uuid = Guid.NewGuid();
        _mockService.Setup(s => s.GetByUuidAsync(uuid)).ReturnsAsync((RealStateAgency?)null);

        // Act
        var result = await _controller.GetByUuid(uuid);

        // Assert
        var actionResult = Assert.IsType<ActionResult<ApiResponse<RealStateAgency>>>(result);
        var notFoundResult = Assert.IsType<NotFoundObjectResult>(actionResult.Result);
        var response = Assert.IsType<ApiResponse<RealStateAgency>>(notFoundResult.Value);

        Assert.False(response.Success);
        Assert.Equal(404, response.StatusCode);
        Assert.Contains("not found", response.Message.ToLower());
    }

    #endregion

    #region GetByCnpj Tests

    [Fact]
    public async Task GetByCnpj_Success_ReturnsOkWithAgency()
    {
        // Arrange
        var agency = CreateTestAgency(1);
        var cnpj = agency.Information.Cnpj;

        _mockService.Setup(s => s.GetByCnpjAsync(cnpj)).ReturnsAsync(agency);

        // Act
        var result = await _controller.GetByCnpj(cnpj);

        // Assert
        var actionResult = Assert.IsType<ActionResult<ApiResponse<RealStateAgency>>>(result);
        var okResult = Assert.IsType<OkObjectResult>(actionResult.Result);
        var response = Assert.IsType<ApiResponse<RealStateAgency>>(okResult.Value);

        Assert.True(response.Success);
        Assert.Equal(200, response.StatusCode);
        Assert.Equal("Agency retrieved successfully", response.Message);
        Assert.NotNull(response.Data);
        Assert.Equal(cnpj, response.Data.Information.Cnpj);
    }

    [Fact]
    public async Task GetByCnpj_AgencyNotFound_Returns404()
    {
        // Arrange
        var cnpj = "12345678901234";
        _mockService.Setup(s => s.GetByCnpjAsync(cnpj)).ReturnsAsync((RealStateAgency?)null);

        // Act
        var result = await _controller.GetByCnpj(cnpj);

        // Assert
        var actionResult = Assert.IsType<ActionResult<ApiResponse<RealStateAgency>>>(result);
        var notFoundResult = Assert.IsType<NotFoundObjectResult>(actionResult.Result);
        var response = Assert.IsType<ApiResponse<RealStateAgency>>(notFoundResult.Value);

        Assert.False(response.Success);
        Assert.Equal(404, response.StatusCode);
        Assert.Contains("not found", response.Message.ToLower());
    }

    #endregion

    #region Create Tests

    [Fact]
    public async Task Create_ValidAgency_Returns201Created()
    {
        // Arrange
        var newAgency = CreateTestAgency(0); // ID = 0 for new entity
        var createdAgency = CreateTestAgency(1); // ID = 1 for created entity

        _mockService.Setup(s => s.CreateAsync(newAgency)).ReturnsAsync(createdAgency);

        // Act
        var result = await _controller.Create(newAgency);

        // Assert
        var actionResult = Assert.IsType<ActionResult<ApiResponse<RealStateAgency>>>(result);
        var createdResult = Assert.IsType<CreatedAtActionResult>(actionResult.Result);
        var response = Assert.IsType<ApiResponse<RealStateAgency>>(createdResult.Value);

        Assert.True(response.Success);
        Assert.Equal(201, response.StatusCode);
        Assert.Equal("Agency created successfully", response.Message);
        Assert.NotNull(response.Data);
        Assert.Equal(1, response.Data.Id);
    }

    [Fact]
    public async Task Create_InvalidModel_Returns400BadRequest()
    {
        // Arrange
        var invalidAgency = CreateTestAgency(0);
        invalidAgency.Information.Name = ""; // Invalid - required field

        _controller.ModelState.AddModelError("Information.Name", "The Name field is required.");

        // Act
        var result = await _controller.Create(invalidAgency);

        // Assert
        var actionResult = Assert.IsType<ActionResult<ApiResponse<RealStateAgency>>>(result);
        var badRequestResult = Assert.IsType<BadRequestObjectResult>(actionResult.Result);
        var response = Assert.IsType<ApiResponse<RealStateAgency>>(badRequestResult.Value);

        Assert.False(response.Success);
        Assert.Equal(400, response.StatusCode);
        Assert.Equal("Validation failed", response.Message);
        Assert.NotNull(response.Errors);
        Assert.Contains("Name", response.Errors.First());
    }

    [Fact]
    public async Task Create_DuplicateCnpj_Returns400BadRequest()
    {
        // Arrange
        var newAgency = CreateTestAgency(0);
        var exception = new InvalidOperationException($"Agency with CNPJ {newAgency.Information.Cnpj} already exists.");

        _mockService.Setup(s => s.CreateAsync(newAgency)).ThrowsAsync(exception);

        // Act
        var result = await _controller.Create(newAgency);

        // Assert
        var actionResult = Assert.IsType<ActionResult<ApiResponse<RealStateAgency>>>(result);
        var badRequestResult = Assert.IsType<BadRequestObjectResult>(actionResult.Result);
        var response = Assert.IsType<ApiResponse<RealStateAgency>>(badRequestResult.Value);

        Assert.False(response.Success);
        Assert.Equal(400, response.StatusCode);
        Assert.Contains("already exists", response.Message);
    }

    #endregion

    #region Update Tests

    [Fact]
    public async Task Update_ValidAgency_Returns200Ok()
    {
        // Arrange
        var updatedAgency = CreateTestAgency(1);
        updatedAgency.Information.Name = "Updated Name";

        _mockService.Setup(s => s.UpdateAsync(1, updatedAgency)).ReturnsAsync(updatedAgency);

        // Act
        var result = await _controller.Update(1, updatedAgency);

        // Assert
        var actionResult = Assert.IsType<ActionResult<ApiResponse<RealStateAgency>>>(result);
        var okResult = Assert.IsType<OkObjectResult>(actionResult.Result);
        var response = Assert.IsType<ApiResponse<RealStateAgency>>(okResult.Value);

        Assert.True(response.Success);
        Assert.Equal(200, response.StatusCode);
        Assert.Equal("Agency updated successfully", response.Message);
        Assert.NotNull(response.Data);
        Assert.Equal("Updated Name", response.Data.Information.Name);
    }

    [Fact]
    public async Task Update_InvalidModel_Returns400BadRequest()
    {
        // Arrange
        var invalidAgency = CreateTestAgency(1);
        invalidAgency.Information.Name = "";

        _controller.ModelState.AddModelError("Information.Name", "The Name field is required.");

        // Act
        var result = await _controller.Update(1, invalidAgency);

        // Assert
        var actionResult = Assert.IsType<ActionResult<ApiResponse<RealStateAgency>>>(result);
        var badRequestResult = Assert.IsType<BadRequestObjectResult>(actionResult.Result);
        var response = Assert.IsType<ApiResponse<RealStateAgency>>(badRequestResult.Value);

        Assert.False(response.Success);
        Assert.Equal(400, response.StatusCode);
        Assert.Equal("Validation failed", response.Message);
    }

    [Fact]
    public async Task Update_AgencyNotFound_Returns404()
    {
        // Arrange
        var updatedAgency = CreateTestAgency(1);
        _mockService.Setup(s => s.UpdateAsync(999, updatedAgency)).ReturnsAsync((RealStateAgency?)null);

        // Act
        var result = await _controller.Update(999, updatedAgency);

        // Assert
        var actionResult = Assert.IsType<ActionResult<ApiResponse<RealStateAgency>>>(result);
        var notFoundResult = Assert.IsType<NotFoundObjectResult>(actionResult.Result);
        var response = Assert.IsType<ApiResponse<RealStateAgency>>(notFoundResult.Value);

        Assert.False(response.Success);
        Assert.Equal(404, response.StatusCode);
        Assert.Contains("not found", response.Message.ToLower());
    }

    #endregion

    #region Delete Tests

    [Fact]
    public async Task Delete_ExistingAgency_Returns200Ok()
    {
        // Arrange
        _mockService.Setup(s => s.DeleteAsync(1)).ReturnsAsync(true);

        // Act
        var result = await _controller.Delete(1);

        // Assert
        var actionResult = Assert.IsType<ActionResult<ApiResponse<object>>>(result);
        var okResult = Assert.IsType<OkObjectResult>(actionResult.Result);
        var response = Assert.IsType<ApiResponse<object>>(okResult.Value);

        Assert.True(response.Success);
        Assert.Equal(200, response.StatusCode);
        Assert.Equal("Agency deleted successfully", response.Message);
        Assert.NotNull(response.Data);
    }

    [Fact]
    public async Task Delete_AgencyNotFound_Returns404()
    {
        // Arrange
        _mockService.Setup(s => s.DeleteAsync(999)).ReturnsAsync(false);

        // Act
        var result = await _controller.Delete(999);

        // Assert
        var actionResult = Assert.IsType<ActionResult<ApiResponse<object>>>(result);
        var notFoundResult = Assert.IsType<NotFoundObjectResult>(actionResult.Result);
        var response = Assert.IsType<ApiResponse<object>>(notFoundResult.Value);

        Assert.False(response.Success);
        Assert.Equal(404, response.StatusCode);
        Assert.Contains("not found", response.Message.ToLower());
    }

    #endregion

    #region Helper Methods

    private static RealStateAgency CreateTestAgency(long id)
    {
        return new RealStateAgency
        {
            Id = id,
            UniqueId = Guid.NewGuid(),
            Information = new RealStateAgencyInformation
            {
                Name = $"Test Agency {id}",
                Cnpj = $"1234567890{(id.ToString("D2"))}",
                Email = $"test{id}@agency.com",
                Phone = $"+5511999999{id.ToString("D2")}"
            },
            Address = new RealStateAgencyAddress
            {
                Street = "Test Street",
                Number = $"{id}",
                Complement = "Test Complement",
                City = "São Paulo",
                State = "SP",
                ZipCode = $"01234-56{id.ToString("D2")}",
                Country = "Brasil"
            },
            Employees = new List<Employee>()
        };
    }

    #endregion
}
