using System;
using System.Collections.Generic;
using UnityEngine;

namespace MudRider.Core
{
    /// <summary>
    /// Lightweight service locator. Services are registered once by <see cref="ServiceInitializer"/>
    /// during boot and resolved by type. This keeps systems decoupled without relying on scattered
    /// static singletons or per-frame FindObjectOfType calls.
    /// </summary>
    public static class GameServices
    {
        private static readonly Dictionary<Type, object> Services = new Dictionary<Type, object>();

        public static bool IsInitialized { get; private set; }

        public static event Action OnServicesReady;

        public static void Register<T>(T service) where T : class
        {
            if (service == null)
            {
                throw new ArgumentNullException(nameof(service));
            }

            Services[typeof(T)] = service;
        }

        public static T Get<T>() where T : class
        {
            if (Services.TryGetValue(typeof(T), out var service))
            {
                return (T)service;
            }

            Debug.LogError($"[GameServices] Service of type {typeof(T).Name} has not been registered.");
            return null;
        }

        public static bool TryGet<T>(out T service) where T : class
        {
            if (Services.TryGetValue(typeof(T), out var found))
            {
                service = (T)found;
                return true;
            }

            service = null;
            return false;
        }

        public static bool Has<T>() where T : class
        {
            return Services.ContainsKey(typeof(T));
        }

        internal static void MarkReady()
        {
            IsInitialized = true;
            OnServicesReady?.Invoke();
        }

        internal static void Clear()
        {
            Services.Clear();
            IsInitialized = false;
        }
    }
}
