namespace UserManagement.Application.DTO
{
    public class UserListDto
    {
        public string Id { get; set; }
        public string FirstName { get; set; }
        public string LastName { get; set; }
        public string NationalId { get; set; }
        public DateOnly DateOfBirth { get; set; }
        public string Job { get; set; }
        public string Education { get; set; }
        public string UserId { get; set; }
        public string Role { get; set; }
    }
}
