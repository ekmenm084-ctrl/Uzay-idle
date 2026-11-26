using System;
using System.Collections.Generic;
using UnityEngine;

namespace AstroCore.Core
{
    /// <summary>
    /// Tüm oyun içi olayların (struct) uyguladığı işaretleyici arayüz.
    /// Struct tabanlı olaylar çöp bellek (GC allocation) üretmez.
    /// </summary>
    public interface IGameEvent { }

    /// <summary>
    /// Sistemlerin (Binalar, Drone'lar, Ekonomi ve UI) birbirine doğrudan referans tutmadan
    /// haberleşmesini sağlayan merkezi, tip güvenli olay veriyolu.
    /// </summary>
    public static class EventBus
    {
        private interface IChannel
        {
            void Clear();
        }

        private sealed class Channel<T> : IChannel where T : struct, IGameEvent
        {
            private Action<T> listeners;

            public void Subscribe(Action<T> callback)
            {
                listeners -= callback;
                listeners += callback;
            }

            public void Unsubscribe(Action<T> callback)
            {
                listeners -= callback;
            }

            public void Publish(T gameEvent)
            {
                listeners?.Invoke(gameEvent);
            }

            public void Clear()
            {
                listeners = null;
            }
        }

        private static readonly Dictionary<Type, IChannel> Channels = new Dictionary<Type, IChannel>(32);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnDomainReload()
        {
            ClearAll();
        }

        public static void Subscribe<T>(Action<T> callback) where T : struct, IGameEvent
        {
            if (callback == null) return;
            GetOrCreateChannel<T>().Subscribe(callback);
        }

        public static void Unsubscribe<T>(Action<T> callback) where T : struct, IGameEvent
        {
            if (callback == null) return;
            if (Channels.TryGetValue(typeof(T), out IChannel channel) && channel is Channel<T> typed)
            {
                typed.Unsubscribe(callback);
            }
        }

        public static void Publish<T>(T gameEvent) where T : struct, IGameEvent
        {
            if (Channels.TryGetValue(typeof(T), out IChannel channel) && channel is Channel<T> typed)
            {
                typed.Publish(gameEvent);
            }
        }

        public static void ClearAll()
        {
            foreach (var kvp in Channels)
            {
                kvp.Value.Clear();
            }
            Channels.Clear();
        }

        private static Channel<T> GetOrCreateChannel<T>() where T : struct, IGameEvent
        {
            Type type = typeof(T);
            if (!Channels.TryGetValue(type, out IChannel channel))
            {
                var created = new Channel<T>();
                Channels[type] = created;
                return created;
            }
            return (Channel<T>)channel;
        }
    }
}
