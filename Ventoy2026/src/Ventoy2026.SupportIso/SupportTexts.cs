namespace Ventoy2026.SupportIso;

/// <summary>Texts of the support screen, in the language of the boot menu.</summary>
/// <param name="spanish">Whether to use Spanish. Otherwise, English.</param>
internal sealed class SupportTexts(bool spanish)
{
    /// <summary>Gets the kinds of problem, in the order of the menu.</summary>
    public IReadOnlyList<string> Problems => spanish
        ? ["Una imagen no arranca", "Secure Boot o UEFI", "ventoy.json o instalación desatendida", "Equipo o pendrive no reconocido"]
        : ["An image does not boot", "Secure Boot or UEFI", "ventoy.json or unattended installation", "Computer or USB drive not recognised"];

    /// <summary>Gets the title.</summary>
    public string Title => Choose("Soporte", "Support");

    /// <summary>Gets the notice about what is sent.</summary>
    public string Notice => Choose(
        "Se enviará lo que escribas, la versión de Ventoy y el modelo, la memoria y el arranque de este equipo.",
        "What you write, the version of Ventoy, and the model, memory and firmware of this computer will be sent.");

    /// <summary>Gets the question about the kind of problem.</summary>
    public string AskProblem => Choose("Tipo de problema", "Kind of problem");

    /// <summary>Gets the question about what happened.</summary>
    public string AskDescription => Choose("Qué ha pasado", "What happened");

    /// <summary>Gets the question about the address.</summary>
    public string AskContact => Choose("Correo para responderte (opcional)", "Email to answer you (optional)");

    /// <summary>Gets the question before sending.</summary>
    public string AskSend => Choose("¿Enviar? S/N", "Send? Y/N");

    /// <summary>Gets the letter that means yes.</summary>
    public string Yes => Choose("S", "Y");

    /// <summary>Gets the message while sending.</summary>
    public string Sending => Choose("Enviando...", "Sending...");

    /// <summary>Gets the message without network.</summary>
    public string NoNetwork => Choose("No hay conexión por cable.", "There is no wired connection.");

    /// <summary>Gets the instructions when it was not sent.</summary>
    public string NotSent => Choose(
        "El informe no se ha enviado ni se guarda. Haz una foto de esta pantalla y escríbelo en https://support.croket.tech",
        "The report was not sent and is not saved. Take a photo of this screen and write it at https://support.croket.tech");

    /// <summary>Gets the last message.</summary>
    public string Restart => Choose("Pulsa Intro para reiniciar.", "Press Enter to restart.");

    /// <summary>Explains how the sending ended.</summary>
    /// <param name="result">Answer of the service.</param>
    /// <returns>The text.</returns>
    public string Describe(SendResult result)
    {
        ArgumentNullException.ThrowIfNull(result);
        return result switch
        {
            { Outcome: SendOutcome.Accepted, ReportCode: { } code } => Choose($"Informe recibido: {code}", $"Report received: {code}"),
            { Outcome: SendOutcome.Accepted } => Choose("Informe recibido, sin número.", "Report received, without a number."),
            { Outcome: SendOutcome.Rejected } => Choose($"El servicio de soporte no ha aceptado el informe (error {result.Status}).", $"The support service did not accept the report (error {result.Status})."),
            _ => Choose("El servicio de soporte no responde.", "The support service does not answer.")
        };
    }

    private string Choose(string inSpanish, string inEnglish) => spanish ? inSpanish : inEnglish;
}
