using Microsoft.AspNetCore.Identity;

namespace Modules.Identity.Features;

internal class TurkishIdentityErrorDescriber : IdentityErrorDescriber
{
    private static IdentityError Error(string code, string description) => new() { Code = code, Description = description };

    public override IdentityError DuplicateEmail(string email) => Error(nameof(DuplicateEmail), "Bu e-posta adresi zaten kayıtlı.");
    public override IdentityError DuplicateUserName(string userName) => Error(nameof(DuplicateEmail), "Bu e-posta adresi zaten kayıtlı.");
    public override IdentityError InvalidEmail(string? email) => Error(nameof(InvalidEmail), "E-posta adresi geçersiz.");
    public override IdentityError InvalidUserName(string? userName) => Error(nameof(InvalidEmail), "E-posta adresi geçersiz.");
    public override IdentityError PasswordTooShort(int length) => Error(nameof(PasswordTooShort), $"Parola en az {length} karakter olmalıdır.");
}
