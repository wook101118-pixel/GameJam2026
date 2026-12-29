using System;
using UnityEngine;
using UnityEngine.InputSystem;

public static class GameKeys
{
    public enum Action { Up, Left, Down, Right, Pause, Queen, Map, Save, Title }
    private static readonly Key[] defaults = { Key.W, Key.A, Key.S, Key.D, Key.Space, Key.Home, Key.Tab, Key.F5, Key.F10 };
    private static readonly Key[] keys = (Key[])defaults.Clone();
    public static Key Get(Action action) => keys[(int)action];
    public static bool Pressed(Action action) => Keyboard.current != null && Keyboard.current[Get(action)].wasPressedThisFrame;
    public static float Held(Action action) => Keyboard.current[Get(action)].ReadValue();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Load()
    {
        for (int i = 0; i < keys.Length; i++)
        {
            var key = (Key)PlayerPrefs.GetInt("Binding." + (Action)i, (int)defaults[i]);
            keys[i] = Allowed(key) ? key : defaults[i];
        }
    }

    private static bool Allowed(Key key) =>
        (key >= Key.A && key <= Key.Z) || (key >= Key.F1 && key <= Key.F12) ||
        key == Key.Space || key == Key.Home || key == Key.Tab ||
        key == Key.UpArrow || key == Key.DownArrow || key == Key.LeftArrow || key == Key.RightArrow;

    public static bool Bind(Action action, Key key)
    {
        if (!Allowed(key)) return false;
        int other = Array.IndexOf(keys, key);
        if (other >= 0) keys[other] = Get(action);
        keys[(int)action] = key;
        Save();
        return true;
    }

    public static void Reset()
    {
        Array.Copy(defaults, keys, keys.Length);
        Save();
    }

    private static void Save()
    {
        for (int i = 0; i < keys.Length; i++) PlayerPrefs.SetInt("Binding." + (Action)i, (int)keys[i]);
        PlayerPrefs.Save();
    }
}
