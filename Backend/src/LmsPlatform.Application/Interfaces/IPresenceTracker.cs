namespace LmsPlatform.Application.Interfaces;

public interface IPresenceTracker
{
    /// يرجّع true لو هذا أول اتصال للمستخدم (أصبح متصلًا الآن)
    bool UserConnected(int userId);

    /// يرجّع true لو هذا آخر اتصال للمستخدم (أصبح غير متصل الآن)
    bool UserDisconnected(int userId);

    bool IsOnline(int userId);
}