using System;
using System.Net;
using System.Threading.Tasks;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using SFA.DAS.DigitalCertificates.Api.Models.Certificates;
using SFA.DAS.DigitalCertificates.Application.Commands.CreateCertificatePrintRequest;
using SFA.DAS.DigitalCertificates.Application.Queries.GetFrameworkCertificate;
using SFA.DAS.DigitalCertificates.Application.Queries.GetStandardCertificate;

namespace SFA.DAS.DigitalCertificates.Api.Controllers
{
    [ApiController]
    [Route("certificates/")]
    public class CertificatesController : ControllerBase
    {
        private readonly IMediator _mediator;
        private readonly ILogger<CertificatesController> _logger;

        public CertificatesController(IMediator mediator, ILogger<CertificatesController> logger)
        {
            _mediator = mediator;
            _logger = logger;
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetStandardCertificate([FromRoute] Guid id)
        {
            try
            {
                var result = await _mediator.Send(new GetStandardCertificateQuery(id));

                if (result == null) return NotFound();

                var response = (GetStandardCertificateResponse)result;
                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error attempting to retrieve certificate {CertificateId}", id);
                return new StatusCodeResult((int)HttpStatusCode.InternalServerError);
            }
        }

        [HttpGet("{id}/framework")]
        public async Task<IActionResult> GetFrameworkCertificate([FromRoute] Guid id)
        {
            try
            {
                var result = await _mediator.Send(new GetFrameworkCertificateQuery(id));

                if (result == null) return NotFound();

                var response = (GetFrameworkCertificateResponse)result;
                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error attempting to retrieve framework certificate {FrameworkLearnerId}", id);
                return new StatusCodeResult((int)HttpStatusCode.InternalServerError);
            }
        }

        [HttpPost("{id}/printrequest")]
        public async Task<IActionResult> CreatePrintRequest([FromRoute] Guid id, [FromBody] CreatePrintRequest request)
        {
            try
            {
                var command = (CreateCertificatePrintRequestCommand)request;
                command.CertificateId = id;
                await _mediator.Send(command);
                return NoContent();
            }
            catch (ConflictException ex)
            {
                _logger.LogInformation(ex, "Certificate print request conflicts for certificate {CertificateId}", id);
                return StatusCode((int)HttpStatusCode.Conflict);
            }
            catch (ArgumentException ex)
            {
                _logger.LogWarning(ex, "Bad request when attempting to create print request for certificate {CertificateId}", id);
                return BadRequest();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error attempting to create print request for certificate {CertificateId}", id);
                return new StatusCodeResult((int)HttpStatusCode.InternalServerError);
            }
        }
    }
}
