using Chd.Identity.Asymmetric.Api.Entities;
using Chd.Security.DTOs;
using Chd.Security.Interfaces;
using Chd.Security.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

[ApiController]
[Route("[controller]")]
public class TokenBuilderController : ControllerBase
{
    private readonly ServiceAuthorizationDBContext _db;
    private readonly ITokenService _tokens;

    public TokenBuilderController(ServiceAuthorizationDBContext db, ITokenService tokens)
    {
        _db = db;
        _tokens = tokens;
    }

    [AllowAnonymous]
    [HttpPost("login")]
    public string Login(UserModel userModel)
    {
        if (string.IsNullOrEmpty(userModel.UserName) || string.IsNullOrEmpty(userModel.Password) || string.IsNullOrEmpty(userModel.ApplicationName))
            return "Error";

        var posted = userModel.Password;
        var hashed = posted.ToMd5();
        var match = _db.Users
            .Where(user => user.Name == userModel.UserName
                && (user.Password == posted || user.Password == hashed)
                && user.ApplicationUserRoles.Any(link => link.Application.Name == userModel.ApplicationName))
            .Select(user => new
            {
                user.Id,
                user.Name,
                user.Actor,
                user.AuthenticationTypeId,
                Expiration = user.ApplicationUserRoles
                    .Where(link => link.Application.Name == userModel.ApplicationName)
                    .Select(link => link.Application.TicketExpirationSecond)
                    .FirstOrDefault(),
                Roles = user.ApplicationUserRoles.Select(link => link.Role.Name).ToList(),
            })
            .FirstOrDefault();

        if (match == null)
            return "Error";

        var minutes = match.Expiration ?? 480;
        return _tokens.BuildToken(new UserDTO
        {
            Id = match.Id,
            UserName = match.Name,
            Actor = match.Actor,
            Roles = match.Roles,
            AuthenticationType = (global::AuthenticationType)(match.AuthenticationTypeId ?? 0),
        }, minutes) ?? "Error";
    }
}
