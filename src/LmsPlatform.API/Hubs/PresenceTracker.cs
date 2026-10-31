using System.Collections.Concurrent;
using LmsPlatform.Application.Interfaces;

namespace LmsPlatform.API.Hubs;

/// عدّاد اتصالات لكل مستخدم (تبويبات وأجهزة متعددة). في الذاكرة، يُصفَّر عند Recycle
public class PresenceTracker : IPresenceTracker
{
    private readonly ConcurrentDictionary<int, int> _connections = new();

    public bool UserConnected(int userId)
        => _connections.AddOrUpdate(userId, 1, (_, count) => count + 1) == 1;

    public bool UserDisconnected(int userId)
    {
        while (true)
        {
            if (!_connections.TryGetValue(userId, out var count)) return false;

            if (count <= 1)
            {
                if (_connections.TryRemove(new KeyValuePair<int, int>(userId, count))) return true;
            }
            else if (_connections.TryUpdate(userId, count - 1, count))
            {
                return false;
            }
        }
    }

    public bool IsOnline(int userId) => _connections.ContainsKey(userId);
}