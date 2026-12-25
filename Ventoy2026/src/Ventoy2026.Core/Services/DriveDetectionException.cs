namespace Ventoy2026.Core.Services;

/// <summary>The drives could not be read. It is not the same as having none.</summary>
public sealed class DriveDetectionException : Exception
{
    /// <summary>Initializes a new instance of the <see cref="DriveDetectionException"/> class.</summary>
    public DriveDetectionException()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="DriveDetectionException"/> class.</summary>
    /// <param name="message">What happened.</param>
    public DriveDetectionException(string message)
        : base(message)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="DriveDetectionException"/> class.</summary>
    /// <param name="message">What happened.</param>
    /// <param name="innerException">Cause.</param>
    public DriveDetectionException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
