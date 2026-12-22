using SmartCare.API.Exceptions;

namespace SmartCare.API.Services;

public static class PasswordRules
{
    public static void EnsureValid(string password)
    {
        if (string.IsNullOrWhiteSpace(password) || password.Length < 8 || password.Length > 128)
        {
            throw AppException.Validation("Le mot de passe doit contenir entre 8 et 128 caractères.");
        }

        if (!password.Any(char.IsUpper) || !password.Any(char.IsLower) || !password.Any(char.IsDigit))
        {
            throw AppException.Validation("Le mot de passe doit contenir une majuscule, une minuscule et un chiffre.");
        }
    }
}

public static class Paging
{
    public static (int Page, int PageSize) Normalize(int page, int pageSize)
    {
        if (page < 1)
        {
            throw AppException.Validation("Le numéro de page doit être supérieur ou égal à 1.");
        }

        if (pageSize is < 1 or > 100)
        {
            throw AppException.Validation("La taille de page doit être comprise entre 1 et 100.");
        }

        return (page, pageSize);
    }
}
