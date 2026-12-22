namespace SmartCare.API.Data;

public static class DbErrors
{
    public static bool IsUniqueViolation(DbUpdateException exception)
    {
        var text = exception.InnerException?.Message ?? exception.Message;
        return text.Contains("UNIQUE", StringComparison.OrdinalIgnoreCase)
               || text.Contains("duplicate", StringComparison.OrdinalIgnoreCase);
    }
}
