namespace Ventoy2026.Core.Services;

/// <summary>The configuration on the drive cannot be read. Nothing is written, so that it is not lost.</summary>
public sealed class VentoyConfigurationException : Exception
{
    /// <summary>Initializes a new instance of the <see cref="VentoyConfigurationException"/> class.</summary>
    public VentoyConfigurationException()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="VentoyConfigurationException"/> class.</summary>
    /// <param name="message">Message for the user.</param>
    public VentoyConfigurationException(string message)
        : base(message)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="VentoyConfigurationException"/> class.</summary>
    /// <param name="message">Message for the user.</param>
    /// <param name="innerException">Cause.</param>
    public VentoyConfigurationException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
