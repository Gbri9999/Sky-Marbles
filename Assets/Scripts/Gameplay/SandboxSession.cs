using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class SandboxSession
{
    public const string Setup = "SandboxSetup", Run = "SandboxRun";
    public static bool Active => IsSandbox(SceneManager.GetActiveScene().name);
    private static bool IsSandbox(string scene) => scene == Setup || scene == Run;
    public static readonly Dictionary<string,string> Equipment = new Dictionary<string,string>();
    public static readonly string[] EventIds = { "Earthquake2", "Frost1", "Grip1", "Laser1", "Mirror7" };
    public static readonly string[] PlatformNames = { "Classic", "Green", "Crayon", "Winner", "Candy", "Piano" };
    public static readonly Weights Events = new Weights(EventIds.Length);
    public static readonly Weights Platforms = new Weights(PlatformNames.Length);
    public static int Interval = 10, Spacing = 3, MaxSpeed = 10, BaseSpeed = 1;
    public static bool Unlimited = true;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Initialize()
    {
        Reset();
        SceneManager.activeSceneChanged -= ChangedScene;
        SceneManager.activeSceneChanged += ChangedScene;
    }

    private static void ChangedScene(Scene oldScene, Scene newScene)
    {
        if (IsSandbox(oldScene.name) && !IsSandbox(newScene.name)) Reset();
    }

    private static void Reset()
    {
        Equipment.Clear();
        Events.Reset(); Platforms.Reset();
        Interval = MaxSpeed = 10;
        Spacing = 3; BaseSpeed = 1; Unlimited = true;
    }

    public sealed class Weights
    {
        public readonly bool[] Enabled;
        public readonly int[] Values;
        public Weights(int count)
        {
            Enabled = new bool[count]; Values = new int[count]; Reset();
        }
        public void Reset()
        {
            for (int i = 0; i < Values.Length; i++) { Enabled[i] = true; Values[i] = 100 / Values.Length + (i < 100 % Values.Length ? 1 : 0); }
        }
        public void Toggle(int index)
        {
            Enabled[index] = !Enabled[index];
            if (Enabled[index])
            {
                int count = Array.FindAll(Enabled, active => active).Length;
                SetPercent(index, Mathf.RoundToInt(100f / count));
            }
            else Distribute(100, -1);
        }

        public void SetPercent(int index, int percent)
        {
            int count = Array.FindAll(Enabled, active => active).Length;
            Values[index] = count == 1 ? 100 : Mathf.Clamp(percent, 0, 100);
            Distribute(100 - Values[index], index);
        }

        private void Distribute(int remaining, int except)
        {
            int total = 0, count = 0;
            for (int i = 0; i < Values.Length; i++)
                if (i != except && Enabled[i]) { total += Values[i]; count++; }
            int cumulative = 0, allocated = 0;
            for (int i = 0; i < Values.Length; i++)
            {
                if (i == except || !Enabled[i]) continue;
                cumulative += total > 0 ? Values[i] : 1;
                int target = Mathf.RoundToInt((float)remaining * cumulative / (total > 0 ? total : count));
                Values[i] = target - allocated;
                allocated = target;
            }
        }
        public int Total
        {
            get
            {
                int sum = 0;
                for (int i = 0; i < Values.Length; i++) if (Enabled[i]) sum += Values[i];
                return sum;
            }
        }
        public int Pick(System.Random random)
        {
            int total = Total;
            if (total == 0) return -1;
            int roll = random.Next(total);
            for (int i = 0; i < Values.Length; i++)
                if (Enabled[i] && (roll -= Values[i]) < 0) return i;
            return -1;
        }
    }
}
