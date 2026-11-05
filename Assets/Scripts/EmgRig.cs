using System;
using System.Globalization;
using System.Net;
using System.Net.Sockets;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;

public enum Muscle
{
    Rest,
    Close,
    Open,
    Both
}

/// <summary>
/// Listens for the real EmgEmulator (Raylib, net10).
/// It sends UDP JSON to 127.0.0.1:5005 every frame:
/// {"sequence":1,"timestampMs":0,"connected":true,"emg1":0.4,"emg2":0.0,"active1":false,"active2":false}
/// emg1 is L2 / сжатие, emg2 is R2 / раскрытие, both 0..1.
/// active1/active2 are already past the emulator's own confirm threshold.
/// Touch sliders are the phone control. Keyboard is a desktop fallback only.
/// </summary>
public sealed class EmgRig : IDisposable
{
    public const int Port = 5005;

    public int Close;
    public int Open;
    public int CloseThreshold = 80;
    public int OpenThreshold = 80;
    public bool RightHand = true;
    public bool AllowKeys = true;
    public bool External;
    public bool GamepadConnected;
    public string Source = "Ползунки";
    public string Link = "UDP 127.0.0.1:5005";

    public bool DragClose;
    public bool DragOpen;
    public int DragCloseValue;
    public int DragOpenValue;

    float closeF;
    float openF;
    float externalUntil;
    bool extClose;
    bool extOpen;
    UdpClient udp;
    volatile bool alive;
    readonly object gate = new object();
    bool packet;
    int packetClose, packetOpen;
    bool packetActive1, packetActive2, packetConnected;

    public bool CloseFired => External ? extClose : Close >= CloseThreshold;
    public bool OpenFired => External ? extOpen : Open >= OpenThreshold;
    public float A => Close / 255f;
    public float B => Open / 255f;

    public Muscle Intent
    {
        get
        {
            if (CloseFired && OpenFired) return Muscle.Both;
            if (CloseFired) return Muscle.Close;
            if (OpenFired) return Muscle.Open;
            return Muscle.Rest;
        }
    }

    public void Load()
    {
        RightHand = PlayerPrefs.GetInt("tt_hand", 1) == 1;
        CloseThreshold = PlayerPrefs.GetInt("tt_t0", 80);
        OpenThreshold = PlayerPrefs.GetInt("tt_t1", 80);
    }

    public void Save()
    {
        PlayerPrefs.SetInt("tt_hand", RightHand ? 1 : 0);
        PlayerPrefs.SetInt("tt_t0", CloseThreshold);
        PlayerPrefs.SetInt("tt_t1", OpenThreshold);
        PlayerPrefs.Save();
    }

    public void Listen()
    {
        try
        {
            udp = new UdpClient(new IPEndPoint(IPAddress.Any, Port));
            alive = true;
            udp.BeginReceive(OnPacket, null);
            Link = "Слушаю UDP :" + Port;
        }
        catch (Exception e)
        {
            Link = "Порт " + Port + " занят";
            Debug.LogWarning("Эмулятор ЭМГ: " + e.Message);
        }
    }

    public void Tick(float dt)
    {
        bool got = false;
        int c = 0, o = 0;
        bool a1 = false, a2 = false, connected = false;
        lock (gate)
        {
            if (packet)
            {
                c = packetClose;
                o = packetOpen;
                a1 = packetActive1;
                a2 = packetActive2;
                connected = packetConnected;
                packet = false;
                got = true;
            }
        }

        if (got)
        {
            externalUntil = Time.unscaledTime + 0.35f;
            closeF = c;
            openF = o;
            extClose = a1;
            extOpen = a2;
            GamepadConnected = connected;
        }

        External = Time.unscaledTime < externalUntil;
        if (!External)
        {
            bool keys = AllowKeys;
            closeF = DragClose ? DragCloseValue : Step(closeF, keys && Held(CloseKey), dt);
            openF = DragOpen ? DragOpenValue : Step(openF, keys && Held(OpenKey), dt);
            Source = (DragClose || DragOpen) ? "Касание" : (keys ? "Клавиатура" : "Ползунки");
        }
        else
        {
            if (DragClose) closeF = DragCloseValue;
            if (DragOpen) openF = DragOpenValue;
            Source = (DragClose || DragOpen) ? "Касание" : (GamepadConnected ? "EmgEmulator, геймпад" : "EmgEmulator");
        }

        Close = Mathf.Clamp(Mathf.RoundToInt(closeF), 0, 255);
        Open = Mathf.Clamp(Mathf.RoundToInt(openF), 0, 255);
    }

    public Key CloseKey => RightHand ? Key.J : Key.F;
    public Key OpenKey => RightHand ? Key.K : Key.D;
    public string CloseKeyName => NameOf(CloseKey);
    public string OpenKeyName => NameOf(OpenKey);

    static float Step(float value, bool held, float dt)
    {
        float speed = held ? 780f : 1050f;
        return Mathf.MoveTowards(value, held ? 255f : 0f, speed * dt);
    }

    static bool Held(Key key)
    {
        var keyboard = Keyboard.current;
        return keyboard != null && keyboard[key].isPressed;
    }

    static string NameOf(Key key)
    {
        var keyboard = Keyboard.current;
        if (keyboard == null) return key.ToString();
        string shown = keyboard[key].displayName;
        return string.IsNullOrEmpty(shown) ? key.ToString() : shown;
    }

    void OnPacket(IAsyncResult ar)
    {
        if (!alive || udp == null) return;
        try
        {
            var remote = new IPEndPoint(IPAddress.Any, 0);
            byte[] data = udp.EndReceive(ar, ref remote);
            Apply(Encoding.UTF8.GetString(data));
            if (alive) udp.BeginReceive(OnPacket, null);
        }
        catch
        {
            // Socket closed on exit.
        }
    }

    void Apply(string json)
    {
        if (!TryNum(json, "emg1", out float emg1) || !TryNum(json, "emg2", out float emg2))
            return;
        bool active1 = TryFlag(json, "active1", out bool a1) && a1;
        bool active2 = TryFlag(json, "active2", out bool a2) && a2;
        bool connected = TryFlag(json, "connected", out bool link) && link;
        lock (gate)
        {
            packetClose = Scale(emg1);
            packetOpen = Scale(emg2);
            packetActive1 = active1;
            packetActive2 = active2;
            packetConnected = connected;
            packet = true;
        }
    }

    static int Scale(float value)
    {
        if (value <= 1.5f) return Mathf.Clamp(Mathf.RoundToInt(value * 255f), 0, 255);
        return Mathf.Clamp(Mathf.RoundToInt(value), 0, 255);
    }

    static bool TryFlag(string json, string key, out bool value)
    {
        value = false;
        if (!Seek(json, key, out int i)) return false;
        if (Starts(json, i, "true")) { value = true; return true; }
        if (Starts(json, i, "false")) { value = false; return true; }
        if (TryNumAt(json, i, out float number)) { value = number >= 0.5f; return true; }
        return false;
    }

    static bool TryNum(string json, string key, out float value)
    {
        value = 0f;
        return Seek(json, key, out int i) && TryNumAt(json, i, out value);
    }

    static bool Seek(string json, string key, out int i)
    {
        i = json.IndexOf("\"" + key + "\"", StringComparison.Ordinal);
        if (i < 0) return false;
        i = json.IndexOf(':', i);
        if (i < 0) return false;
        i++;
        while (i < json.Length && char.IsWhiteSpace(json[i])) i++;
        return i < json.Length;
    }

    static bool TryNumAt(string json, int i, out float value)
    {
        value = 0f;
        int start = i;
        while (i < json.Length && (char.IsDigit(json[i]) || json[i] == '.' || json[i] == '-')) i++;
        if (i == start) return false;
        return float.TryParse(json.Substring(start, i - start), NumberStyles.Float, CultureInfo.InvariantCulture, out value);
    }

    static bool Starts(string json, int i, string word)
    {
        return i + word.Length <= json.Length &&
               string.Compare(json, i, word, 0, word.Length, StringComparison.OrdinalIgnoreCase) == 0;
    }

    public void Dispose()
    {
        alive = false;
        if (udp == null) return;
        udp.Close();
        udp = null;
    }
}
