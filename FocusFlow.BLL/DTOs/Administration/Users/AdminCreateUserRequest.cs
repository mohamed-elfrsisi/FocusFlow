namespace FocusFlow.BLL.DTOs.Administration.Users;

public record AdminCreateUserRequest(string FullName, string Email, string Password, string Role);
