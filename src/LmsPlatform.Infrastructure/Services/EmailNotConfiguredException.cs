namespace LmsPlatform.Infrastructure.Services;

/// SMTP غير مُعدّ (بدون مستخدم أو كلمة مرور): لا فائدة من إعادة المحاولة
public class EmailNotConfiguredException : Exception
{
    public EmailNotConfiguredException() : base("SMTP غير مُعدّ") { }
}