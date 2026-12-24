#nullable enable

using System;
using System.Collections.Generic;

namespace UnityEngine
{
    public enum RuntimeInitializeLoadType
    {
        BeforeSceneLoad,
        SubsystemRegistration,
    }

    public enum TextureFormat
    {
        BGRA32,
    }

    [AttributeUsage(AttributeTargets.Method)]
    public sealed class RuntimeInitializeOnLoadMethodAttribute : Attribute
    {
        public RuntimeInitializeOnLoadMethodAttribute(RuntimeInitializeLoadType loadType) => LoadType = loadType;

        public RuntimeInitializeLoadType LoadType { get; }
    }

    [AttributeUsage(AttributeTargets.Class)]
    public sealed class DefaultExecutionOrderAttribute : Attribute
    {
        public DefaultExecutionOrderAttribute(int order) => Order = order;

        public int Order { get; }
    }

    public class Object
    {
        public string name { get; set; } = string.Empty;

        public bool IsDestroyed { get; private set; }

        public static void Destroy(Object target) => target.IsDestroyed = true;

        public static void DontDestroyOnLoad(Object target)
        {
        }
    }

    public class MonoBehaviour : Object
    {
        public GameObject gameObject { get; internal set; } = null!;
    }

    public sealed class GameObject : Object
    {
        public static event Action<MonoBehaviour>? Added;

        public GameObject(string name) => this.name = name;

        public T AddComponent<T>()
            where T : MonoBehaviour, new()
        {
            T component = new() { gameObject = this };
            Added?.Invoke(component);
            return component;
        }
    }

    public sealed class Texture2D : Object
    {
        public Texture2D(int width, int height, TextureFormat format, bool mipChain)
        {
            this.width = width;
            this.height = height;
        }

        public int width { get; }

        public int height { get; }

        public byte[] Bgra { get; private set; } = Array.Empty<byte>();

        public void LoadRawTextureData(byte[] data) => Bgra = (byte[])data.Clone();

        public void Apply(bool updateMipmaps)
        {
        }
    }

    public readonly struct Vector2
    {
        public Vector2(float x, float y)
        {
            this.x = x;
            this.y = y;
        }

        public float x { get; }

        public float y { get; }
    }

    public static class Time
    {
        public static int frameCount { get; set; }

        public static float unscaledTime { get; set; }
    }

    public static class Application
    {
        public static string streamingAssetsPath { get; set; } = string.Empty;
    }

    public static class Mathf
    {
        public static int Clamp(int value, int min, int max) => Math.Clamp(value, min, max);

        public static float Clamp01(float value) => Math.Clamp(value, 0f, 1f);
    }

    public static class Random
    {
        private static readonly System.Random Source = new();

        public static int Range(int minInclusive, int maxExclusive) => Source.Next(minInclusive, maxExclusive);
    }

    public static class PlayerPrefs
    {
        private static readonly Dictionary<string, object> Values = new();

        public static string GetString(string key, string defaultValue) => Values.TryGetValue(key, out object value) ? (string)value : defaultValue;

        public static int GetInt(string key, int defaultValue) => Values.TryGetValue(key, out object value) ? (int)value : defaultValue;

        public static void SetString(string key, string value) => Values[key] = value;

        public static void SetInt(string key, int value) => Values[key] = value;

        public static void DeleteKey(string key) => Values.Remove(key);

        public static void Save()
        {
        }
    }

    public static class Debug
    {
        public static void Log(object message) => Console.WriteLine(message);

        public static void LogWarning(object message) => Console.WriteLine("warning: " + message);

        public static void LogError(object message) => Console.WriteLine("error: " + message);

        public static void LogException(Exception exception) => Console.WriteLine("exception: " + exception);
    }
}
