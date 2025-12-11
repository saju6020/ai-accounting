namespace WorkshopAccounting.Services;

/// <summary>
/// Provides consistent DateTime values across the application
/// </summary>
public interface IDateTimeProvider
{
    /// <summary>
    /// Gets the current UTC DateTime
    /// </summary>
    DateTime UtcNow { get; }
    
    /// <summary>
    /// Gets the current UTC date (time set to 00:00:00)
    /// </summary>
    DateTime Today { get; }
}
