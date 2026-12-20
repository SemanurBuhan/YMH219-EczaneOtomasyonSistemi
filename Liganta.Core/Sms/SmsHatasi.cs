namespace Liganta.Core.Sms;

public sealed class SmsHatasi : Exception
{
    public SmsHatasi(string mesaj)
        : base(mesaj)
    {
    }

    public SmsHatasi(string mesaj, Exception ic)
        : base(mesaj, ic)
    {
    }
}
