namespace WorkshopAccounting.Services;

/// <summary>
/// Default implementation of IDateTimeProvider that uses UTC time
/// </summary>
public class DateTimeProvider : IDateTimeProvider
{
    public DateTime UtcNow => DateTime.UtcNow;
    
    public DateTime Today => DateTime.UtcNow.Date;
}
