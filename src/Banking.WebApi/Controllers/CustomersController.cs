using Banking.Application.Features.Customers;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Banking.WebApi.Controllers;

[ApiController]
[Route("api/customers")]
[Authorize]
public class CustomersController : ControllerBase
{
    private readonly ISender _mediator;

    public CustomersController(ISender mediator)
    {
        _mediator = mediator;
    }

    /// <summary>Customer profile of the current user (stored in MongoDB).</summary>
    [HttpGet("me/profile")]
    public async Task<ActionResult<CustomerProfileDto>> GetMyProfile(CancellationToken cancellationToken)
        => Ok(await _mediator.Send(new GetCustomerProfileQuery(), cancellationToken));

    [HttpPut("me/profile")]
    public async Task<ActionResult<CustomerProfileDto>> SaveMyProfile(
        SaveCustomerProfileCommand command,
        CancellationToken cancellationToken)
        => Ok(await _mediator.Send(command, cancellationToken));
}
