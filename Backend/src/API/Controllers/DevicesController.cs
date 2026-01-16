using Application.Commands;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Threading.Tasks;

namespace API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class DevicesController : ControllerBase
    {
        private readonly IMediator _mediator;

        public DevicesController(IMediator mediator)
        {
            _mediator = mediator;
        }

        /// <summary>
        /// Register a new device
        /// </summary>
        [HttpPost("register")]
        [AllowAnonymous]
        public async Task<ActionResult<RegisterDeviceResponse>> Register([FromBody] RegisterDeviceCommand command)
        {
            try
            {
                var response = await _mediator.Send(command);
                return Ok(response);
            }
            catch (Exception ex)
            {
                return BadRequest(new { error = ex.Message });
            }
        }

        /// <summary>
        /// Device check-in - returns pending commands
        /// </summary>
        [HttpPost("checkin")]
        [Authorize]
        public async Task<ActionResult<CheckInResponse>> CheckIn([FromBody] CheckInCommand command)
        {
            try
            {
                var response = await _mediator.Send(command);
                return Ok(response);
            }
            catch (Exception ex)
            {
                return BadRequest(new { error = ex.Message });
            }
        }

        /// <summary>
        /// Confirm command execution
        /// </summary>
        [HttpPost("command/confirm")]
        [Authorize]
        public async Task<IActionResult> ConfirmCommand([FromBody] ConfirmCommandRequest request)
        {
            try
            {
                // Update command status
                // Implementation here
                return Ok(new { success = true });
            }
            catch (Exception ex)
            {
                return BadRequest(new { error = ex.Message });
            }
        }

        /// <summary>
        /// Manual unlock (admin only)
        /// </summary>
        [HttpPost("{deviceId}/unlock")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> ManualUnlock(Guid deviceId, [FromBody] ManualUnlockRequest request)
        {
            try
            {
                // Create unlock command
                // Implementation here
                return Ok(new { success = true, message = "Unlock command created" });
            }
            catch (Exception ex)
            {
                return BadRequest(new { error = ex.Message });
            }
        }

        /// <summary>
        /// Get device status
        /// </summary>
        [HttpGet("{deviceId}/status")]
        [Authorize]
        public async Task<IActionResult> GetStatus(Guid deviceId)
        {
            try
            {
                // Get device status
                // Implementation here
                return Ok(new { deviceId, status = "Active", isLocked = false });
            }
            catch (Exception ex)
            {
                return BadRequest(new { error = ex.Message });
            }
        }
    }

    public class ConfirmCommandRequest
    {
        public string CommandId { get; set; }
        public bool Success { get; set; }
        public string Error { get; set; }
        public long Timestamp { get; set; }
    }

    public class ManualUnlockRequest
    {
        public string Reason { get; set; }
    }
}
