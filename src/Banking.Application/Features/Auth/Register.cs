using Banking.Application.Common.Interfaces;
using Banking.Domain.Entities;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Banking.Application.Features.Auth;

public record AuthResult(Guid UserId, string FullName, string Role, string AccessToken);

public record RegisterCommand(string Email, string Password, string FullName) : IRequest<AuthResult>;

public sealed class RegisterCommandValidator : AbstractValidator<RegisterCommand>
{
    public RegisterCommandValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(256);
        RuleFor(x => x.Password).NotEmpty().MinimumLength(8).MaximumLength(128);
        RuleFor(x => x.FullName).NotEmpty().MaximumLength(200);
    }
}

public sealed class RegisterCommandHandler : IRequestHandler<RegisterCommand, AuthResult>
{
    private readonly IAppDbContext _db;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IJwtTokenService _jwtTokenService;

    public RegisterCommandHandler(IAppDbContext db, IPasswordHasher passwordHasher, IJwtTokenService jwtTokenService)
    {
        _db = db;
        _passwordHasher = passwordHasher;
        _jwtTokenService = jwtTokenService;
    }

    public async Task<AuthResult> Handle(RegisterCommand request, CancellationToken cancellationToken)
    {
        var email = request.Email.Trim().ToLowerInvariant();

        var exists = await _db.Users.AnyAsync(u => u.Email == email, cancellationToken);
        if (exists)
        {
            throw new ValidationException("A user with this email already exists.");
        }

        var user = User.Create(email, _passwordHasher.Hash(request.Password), request.FullName);
        _db.Users.Add(user);
        await _db.SaveChangesAsync(cancellationToken);

        return new AuthResult(user.Id, user.FullName, user.Role.ToString(), _jwtTokenService.GenerateToken(user));
    }
}
