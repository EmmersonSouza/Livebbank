using FiancaAluguel.Common.Models;
using FiancaAluguel.Service;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Livebbank.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
[Authorize]
public class RealStateAgencyController : ControllerBase
{
    private readonly IRealStateAgencyService _service;
    private readonly ILogger<RealStateAgencyController> _logger;

    public RealStateAgencyController(IRealStateAgencyService service, ILogger<RealStateAgencyController> logger)
    {
        _service = service;
        _logger = logger;
    }

    /// <summary>
    /// Get all real state agencies
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<IEnumerable<RealStateAgency>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<IEnumerable<RealStateAgency>>), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<ApiResponse<IEnumerable<RealStateAgency>>>> GetAll()
    {
        var response = new ApiResponse<IEnumerable<RealStateAgency>>();
        try
        {
            var agencies = await _service.GetAllAsync();
            response = ApiResponse<IEnumerable<RealStateAgency>>.SuccessResponse(
                agencies, 
                "Agencies retrieved successfully", 
                StatusCodes.Status200OK
            );
            response.Metadata.CalculateDuration();
            
            _logger.LogInformation("Retrieved {Count} agencies in {Duration}ms", 
                agencies.Count(), response.Metadata.DurationMs);
            
            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting all agencies");
            response = ApiResponse<IEnumerable<RealStateAgency>>.ServerErrorResponse(
                "An error occurred while retrieving agencies", ex
            );
            response.Metadata.CalculateDuration();
            return StatusCode(StatusCodes.Status500InternalServerError, response);
        }
    }

    /// <summary>
    /// Get a real state agency by ID
    /// </summary>
    [HttpGet("{id}")]
    [ProducesResponseType(typeof(ApiResponse<RealStateAgency>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<RealStateAgency>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<RealStateAgency>), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<ApiResponse<RealStateAgency>>> GetById(long id)
    {
        var response = new ApiResponse<RealStateAgency>();
        try
        {
            var agency = await _service.GetByIdAsync(id);
            if (agency == null)
            {
                response = ApiResponse<RealStateAgency>.NotFoundResponse($"Agency with ID {id} not found");
                response.Metadata.CalculateDuration();
                _logger.LogWarning("Agency with ID {Id} not found", id);
                return NotFound(response);
            }

            response = ApiResponse<RealStateAgency>.SuccessResponse(agency, "Agency retrieved successfully");
            response.Metadata.CalculateDuration();
            _logger.LogInformation("Retrieved agency ID {Id} in {Duration}ms", id, response.Metadata.DurationMs);
            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting agency with ID {Id}", id);
            response = ApiResponse<RealStateAgency>.ServerErrorResponse("An error occurred while retrieving the agency", ex);
            response.Metadata.CalculateDuration();
            return StatusCode(StatusCodes.Status500InternalServerError, response);
        }
    }

    /// <summary>
    /// Get a real state agency by UUID
    /// </summary>
    [HttpGet("uuid/{uuid}")]
    [ProducesResponseType(typeof(ApiResponse<RealStateAgency>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<RealStateAgency>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<RealStateAgency>), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<ApiResponse<RealStateAgency>>> GetByUuid(Guid uuid)
    {
        var response = new ApiResponse<RealStateAgency>();
        try
        {
            var agency = await _service.GetByUuidAsync(uuid);
            if (agency == null)
            {
                response = ApiResponse<RealStateAgency>.NotFoundResponse($"Agency with UUID {uuid} not found");
                response.Metadata.CalculateDuration();
                _logger.LogWarning("Agency with UUID {Uuid} not found", uuid);
                return NotFound(response);
            }

            response = ApiResponse<RealStateAgency>.SuccessResponse(agency, "Agency retrieved successfully");
            response.Metadata.CalculateDuration();
            _logger.LogInformation("Retrieved agency UUID {Uuid} in {Duration}ms", uuid, response.Metadata.DurationMs);
            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting agency with UUID {Uuid}", uuid);
            response = ApiResponse<RealStateAgency>.ServerErrorResponse("An error occurred while retrieving the agency", ex);
            response.Metadata.CalculateDuration();
            return StatusCode(StatusCodes.Status500InternalServerError, response);
        }
    }

    /// <summary>
    /// Get a real state agency by CNPJ
    /// </summary>
    [HttpGet("cnpj/{cnpj}")]
    [ProducesResponseType(typeof(ApiResponse<RealStateAgency>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<RealStateAgency>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<RealStateAgency>), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<ApiResponse<RealStateAgency>>> GetByCnpj(string cnpj)
    {
        var response = new ApiResponse<RealStateAgency>();
        try
        {
            var agency = await _service.GetByCnpjAsync(cnpj);
            if (agency == null)
            {
                response = ApiResponse<RealStateAgency>.NotFoundResponse($"Agency with CNPJ {cnpj} not found");
                response.Metadata.CalculateDuration();
                _logger.LogWarning("Agency with CNPJ {Cnpj} not found", cnpj);
                return NotFound(response);
            }

            response = ApiResponse<RealStateAgency>.SuccessResponse(agency, "Agency retrieved successfully");
            response.Metadata.CalculateDuration();
            _logger.LogInformation("Retrieved agency CNPJ {Cnpj} in {Duration}ms", cnpj, response.Metadata.DurationMs);
            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting agency with CNPJ {Cnpj}", cnpj);
            response = ApiResponse<RealStateAgency>.ServerErrorResponse("An error occurred while retrieving the agency", ex);
            response.Metadata.CalculateDuration();
            return StatusCode(StatusCodes.Status500InternalServerError, response);
        }
    }

    /// <summary>
    /// Create a new real state agency
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<RealStateAgency>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<RealStateAgency>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<RealStateAgency>), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<ApiResponse<RealStateAgency>>> Create([FromBody] RealStateAgency agency)
    {
        var response = new ApiResponse<RealStateAgency>();
        try
        {
            if (!ModelState.IsValid)
            {
                var errors = ModelState.Values
                    .SelectMany(v => v.Errors)
                    .Select(e => e.ErrorMessage)
                    .ToList();
                    
                response = ApiResponse<RealStateAgency>.ErrorResponse(
                    "Validation failed", 
                    StatusCodes.Status400BadRequest, 
                    errors
                );
                response.Metadata.CalculateDuration();
                _logger.LogWarning("Model validation failed for agency creation");
                return BadRequest(response);
            }

            var createdAgency = await _service.CreateAsync(agency);
            response = ApiResponse<RealStateAgency>.CreatedResponse(
                createdAgency, 
                "Agency created successfully"
            );
            response.Metadata.CalculateDuration();
            
            _logger.LogInformation("Created agency ID {Id} (UUID: {Uuid}) in {Duration}ms", 
                createdAgency.Id, createdAgency.UniqueId, response.Metadata.DurationMs);
            
            return CreatedAtAction(nameof(GetById), new { id = createdAgency.Id }, response);
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning(ex, "Invalid operation while creating agency");
            response = ApiResponse<RealStateAgency>.ErrorResponse(
                ex.Message, 
                StatusCodes.Status400BadRequest
            );
            response.Metadata.CalculateDuration();
            return BadRequest(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating agency");
            response = ApiResponse<RealStateAgency>.ServerErrorResponse(
                "An error occurred while creating the agency", ex
            );
            response.Metadata.CalculateDuration();
            return StatusCode(StatusCodes.Status500InternalServerError, response);
        }
    }

    /// <summary>
    /// Update an existing real state agency
    /// </summary>
    [HttpPut("{id}")]
    [ProducesResponseType(typeof(ApiResponse<RealStateAgency>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<RealStateAgency>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<RealStateAgency>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<RealStateAgency>), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<ApiResponse<RealStateAgency>>> Update(long id, [FromBody] RealStateAgency agency)
    {
        var response = new ApiResponse<RealStateAgency>();
        try
        {
            if (!ModelState.IsValid)
            {
                var errors = ModelState.Values
                    .SelectMany(v => v.Errors)
                    .Select(e => e.ErrorMessage)
                    .ToList();
                    
                response = ApiResponse<RealStateAgency>.ErrorResponse(
                    "Validation failed", 
                    StatusCodes.Status400BadRequest, 
                    errors
                );
                response.Metadata.CalculateDuration();
                _logger.LogWarning("Model validation failed for agency update");
                return BadRequest(response);
            }

            var updatedAgency = await _service.UpdateAsync(id, agency);
            if (updatedAgency == null)
            {
                response = ApiResponse<RealStateAgency>.NotFoundResponse($"Agency with ID {id} not found");
                response.Metadata.CalculateDuration();
                _logger.LogWarning("Agency with ID {Id} not found for update", id);
                return NotFound(response);
            }

            response = ApiResponse<RealStateAgency>.SuccessResponse(
                updatedAgency, 
                "Agency updated successfully"
            );
            response.Metadata.CalculateDuration();
            
            _logger.LogInformation("Updated agency ID {Id} in {Duration}ms", 
                id, response.Metadata.DurationMs);
            
            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating agency with ID {Id}", id);
            response = ApiResponse<RealStateAgency>.ServerErrorResponse(
                "An error occurred while updating the agency", ex
            );
            response.Metadata.CalculateDuration();
            return StatusCode(StatusCodes.Status500InternalServerError, response);
        }
    }

    /// <summary>
    /// Delete a real state agency (soft delete)
    /// </summary>
    [HttpDelete("{id}")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<ApiResponse<object>>> Delete(long id)
    {
        var response = new ApiResponse<object>();
        try
        {
            var result = await _service.DeleteAsync(id);
            if (!result)
            {
                response = ApiResponse<object>.NotFoundResponse($"Agency with ID {id} not found");
                response.Metadata.CalculateDuration();
                _logger.LogWarning("Agency with ID {Id} not found for deletion", id);
                return NotFound(response);
            }

            response = ApiResponse<object>.SuccessResponse(
                new { id, deleted = true }, 
                "Agency deleted successfully"
            );
            response.Metadata.CalculateDuration();
            
            _logger.LogInformation("Deleted agency ID {Id} in {Duration}ms", 
                id, response.Metadata.DurationMs);
            
            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting agency with ID {Id}", id);
            response = ApiResponse<object>.ServerErrorResponse(
                "An error occurred while deleting the agency", ex
            );
            response.Metadata.CalculateDuration();
            return StatusCode(StatusCodes.Status500InternalServerError, response);
        }
    }
}
