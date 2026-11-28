namespace UserManagement.Application.DTO
{
    public class UserDto
    {
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string NationalId { get; set; } = string.Empty;
        public DateOnly DateOfBirth { get; set; }
        public string Job { get; set; } = string.Empty;
        public string Education { get; set; } = string.Empty;
    }
}