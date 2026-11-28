using FluentValidation;
using UserManagement.Application.DTO;

namespace UserManagement.Application.Validators
{
    public class UserValidator : AbstractValidator<UserDto>
    {
        public UserValidator()
        {
            RuleFor(u => u.FirstName).NotEmpty().MaximumLength(20);
            RuleFor(u => u.LastName).NotEmpty().MaximumLength(30);
            RuleFor(u => u.NationalId).NotEmpty().Matches(@"^[0-9]{10}$");
            RuleFor(u => u.DateOfBirth).NotEmpty().LessThanOrEqualTo(new DateOnly(2005, 12, 31));
            RuleFor(u => u.Job).NotEmpty().MaximumLength(50);
            RuleFor(u => u.Education).NotEmpty();
        }
    }
}