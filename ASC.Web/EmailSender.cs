using Microsoft.AspNetCore.Identity.UI.Services;

public class EmailSender : IEmailSender
{
    public Task SendEmailAsync(string email, string subject, string htmlMessage)
    {
        // test tạm
        Console.WriteLine($"Send mail to {email}");
        return Task.CompletedTask;
    }
}