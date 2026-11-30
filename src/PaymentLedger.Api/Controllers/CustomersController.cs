using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PaymentLedger.Api.Security;
using PaymentLedger.Application.Common;
using PaymentLedger.Application.Customers;
using PaymentLedger.Domain.Common;

namespace PaymentLedger.Api.Controllers;

[Route("api/v1/customers")]
[Tags("Customers")]
public sealed class CustomersController(ICustomerService customerService) : ApiControllerBase
{
    [HttpPost]
    [Authorize(Policy = Policies.CustomerManagement)]
    [ProducesResponseType<CustomerResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    public async Task<IActionResult> Create(CreateCustomerRequest request, CancellationToken cancellationToken)
    {
        var result = await customerService.CreateAsync(request, cancellationToken);
        if (result.IsFailure)
        {
            return ToProblem(result.Error);
        }

        SetEntityTag(result.Value);
        return CreatedAtAction(nameof(GetById), new { customerId = result.Value.Id }, result.Value);
    }

    [HttpGet("{customerId:guid}")]
    [Authorize(Policy = Policies.LedgerRead)]
    [ProducesResponseType<CustomerResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    public async Task<IActionResult> GetById(Guid customerId, CancellationToken cancellationToken)
    {
        var result = await customerService.GetByIdAsync(customerId, cancellationToken);
        return WithEntityTag(result);
    }

    [HttpGet]
    [Authorize(Policy = Policies.CustomerDirectory)]
    [ProducesResponseType<PagedResult<CustomerResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    public async Task<IActionResult> Search([FromQuery] CustomerSearchQuery query, CancellationToken cancellationToken) =>
        OkOrProblem(await customerService.SearchAsync(query, cancellationToken));

    [HttpPut("{customerId:guid}")]
    [Authorize(Policy = Policies.CustomerManagement)]
    [ProducesResponseType<CustomerResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status412PreconditionFailed, ProblemJson)]
    public async Task<IActionResult> Update(
        Guid customerId,
        UpdateCustomerRequest request,
        [FromHeader(Name = "If-Match")] string? ifMatch,
        CancellationToken cancellationToken)
    {
        if (!EntityTags.TryParseVersion(ifMatch, out var expectedVersion))
        {
            return CreateProblem(
                StatusCodes.Status400BadRequest,
                "INVALID_IF_MATCH",
                "Invalid If-Match header",
                "If-Match must contain the ETag returned by a previous read of the customer.");
        }

        var result = await customerService.UpdateAsync(customerId, request, expectedVersion, cancellationToken);
        return WithEntityTag(result);
    }

    private IActionResult WithEntityTag(Result<CustomerResponse> result)
    {
        if (result.IsFailure)
        {
            return ToProblem(result.Error);
        }

        SetEntityTag(result.Value);
        return Ok(result.Value);
    }

    private void SetEntityTag(CustomerResponse customer) => Response.Headers.ETag = EntityTags.From(customer.Version);
}
