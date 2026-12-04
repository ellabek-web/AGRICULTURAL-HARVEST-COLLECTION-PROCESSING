using System.ComponentModel.DataAnnotations;

namespace HarvestProcessing.Api.Dtos;

public record LoginRequest(
    [Required] string Username,
    [Required] string Password);

public record UserProfileDto(
    int UserId,
    string Username,
    string FullName,
    bool IsActive,
    IReadOnlyList<string> Roles,
    IReadOnlyList<string> Permissions);

public record LoginResponse(
    string Token,
    UserProfileDto User);
