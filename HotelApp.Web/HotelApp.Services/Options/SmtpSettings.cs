namespace HotelApp.Services.Options;

public sealed class SmtpSettings
{
    public const string SectionName = "SmtpSettings";

    public bool Enabled { get; set; }
    public string Host { get; set; } = string.Empty;
    public int Port { get; set; } = 587;
    public string From { get; set; } = "reservations@hotelatlas.ma";
    public string FromName { get; set; } = "Hôtel Atlas Royal";
    public string User { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}
