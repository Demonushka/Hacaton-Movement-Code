#if false
using System;
using System.Globalization;
using System.Net;
using System.Net.Sockets;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;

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

	private float closeF;

	private float openF;

	private float externalUntil;

	private bool extClose;

	private bool extOpen;

	private UdpClient udp;

	private volatile bool alive;

	private readonly object gate = new object();

	private bool packet;

	private int packetClose;

	private int packetOpen;

	private bool packetActive1;

	private bool packetActive2;

	private bool packetConnected;

	public bool CloseFired
	{
		get
		{
			if (!External)
			{
				return Close >= CloseThreshold;
			}
			return extClose;
		}
	}

	public bool OpenFired
	{
		get
		{
			if (!External)
			{
				return Open >= OpenThreshold;
			}
			return extOpen;
		}
	}

	public float A => (float)Close / 255f;

	public float B => (float)Open / 255f;

	public Muscle Intent
	{
		get
		{
			if (CloseFired && OpenFired)
			{
				return Muscle.Both;
			}
			if (CloseFired)
			{
				return Muscle.Close;
			}
			if (OpenFired)
			{
				return Muscle.Open;
			}
			return Muscle.Rest;
		}
	}

	public Key CloseKey
	{
		get
		{
			if (!RightHand)
			{
				return Key.F;
			}
			return Key.J;
		}
	}

	public Key OpenKey
	{
		get
		{
			if (!RightHand)
			{
				return Key.D;
			}
			return Key.K;
		}
	}

	public string CloseKeyName => NameOf(CloseKey);

	public string OpenKeyName => NameOf(OpenKey);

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
			udp = new UdpClient(new IPEndPoint(IPAddress.Any, 5005));
			alive = true;
			udp.BeginReceive(OnPacket, null);
			Link = "Слушаю UDP :" + 5005;
		}
		catch (Exception ex)
		{
			Link = "Порт " + 5005 + " занят";
			Debug.LogWarning("Эмулятор ЭМГ: " + ex.Message);
		}
	}

	public void Tick(float dt)
	{
		bool flag = false;
		int num = 0;
		int num2 = 0;
		bool flag2 = false;
		bool flag3 = false;
		bool gamepadConnected = false;
		lock (gate)
		{
			if (packet)
			{
				num = packetClose;
				num2 = packetOpen;
				flag2 = packetActive1;
				flag3 = packetActive2;
				gamepadConnected = packetConnected;
				packet = false;
				flag = true;
			}
		}
		if (flag)
		{
			externalUntil = Time.unscaledTime + 0.35f;
			closeF = num;
			openF = num2;
			extClose = flag2;
			extOpen = flag3;
			GamepadConnected = gamepadConnected;
		}
		External = Time.unscaledTime < externalUntil;
		float emg = 0f;
		float emg2 = 0f;
		bool flag4 = !External && ReadTriggers(out emg, out emg2);
		if (!External)
		{
			bool flag5 = AllowKeys && !flag4;
			ref float reference = ref closeF;
			float num3;
			if (DragClose)
			{
				num3 = DragCloseValue;
			}
			else
			{
				num3 = (flag4 ? ((float)Scale(emg)) : Step(closeF, flag5 && Held(CloseKey), dt));
			}
			reference = num3;
			ref float reference2 = ref openF;
			float num4;
			if (DragOpen)
			{
				num4 = DragOpenValue;
			}
			else
			{
				num4 = (flag4 ? ((float)Scale(emg2)) : Step(openF, flag5 && Held(OpenKey), dt));
			}
			reference2 = num4;
			if (DragClose || DragOpen)
			{
				Source = "Касание";
			}
			else if (flag4)
			{
				Source = "Геймпад L2/R2";
			}
			else
			{
				Source = (flag5 ? "Клавиатура" : "Ползунки");
			}
		}
		else
		{
			if (DragClose)
			{
				closeF = DragCloseValue;
			}
			if (DragOpen)
			{
				openF = DragOpenValue;
			}
			ref string source = ref Source;
			string text;
			if (DragClose || DragOpen)
			{
				text = "Касание";
			}
			else
			{
				text = (GamepadConnected ? "EmgEmulator, геймпад" : "EmgEmulator");
			}
			source = text;
		}
		Close = Mathf.Clamp(Mathf.RoundToInt(closeF), 0, 255);
		Open = Mathf.Clamp(Mathf.RoundToInt(openF), 0, 255);
	}

	private static float Step(float value, bool held, float dt)
	{
		float num = (held ? 780f : 1050f);
		return Mathf.MoveTowards(value, held ? 255f : 0f, num * dt);
	}

	private static bool Held(Key key)
	{
		return Keyboard.current?[key].isPressed ?? false;
	}

	private static bool ReadTriggers(out float emg1, out float emg2)
	{
		emg1 = 0f;
		emg2 = 0f;
		Gamepad current = Gamepad.current;
		if (current == null)
		{
			return false;
		}
		emg1 = current.leftTrigger.ReadValue();
		emg2 = current.rightTrigger.ReadValue();
		return emg1 > 0.02f || emg2 > 0.02f;
	}

	private static string NameOf(Key key)
	{
		Keyboard current = Keyboard.current;
		if (current == null)
		{
			return key.ToString();
		}
		string displayName = current[key].displayName;
		if (!string.IsNullOrEmpty(displayName))
		{
			return displayName;
		}
		return key.ToString();
	}

	private void OnPacket(IAsyncResult ar)
	{
		if (!alive || udp == null)
		{
			return;
		}
		try
		{
			IPEndPoint remoteEP = new IPEndPoint(IPAddress.Any, 0);
			byte[] bytes = udp.EndReceive(ar, ref remoteEP);
			Apply(Encoding.UTF8.GetString(bytes));
			if (alive)
			{
				udp.BeginReceive(OnPacket, null);
			}
		}
		catch
		{
		}
	}

	private void Apply(string json)
	{
		if (!TryNum(json, "emg1", out var value) || !TryNum(json, "emg2", out var value2))
		{
			return;
		}
		bool flag = TryFlag(json, "active1", out var value3) & value3;
		bool flag2 = TryFlag(json, "active2", out var value4) & value4;
		bool flag3 = TryFlag(json, "connected", out var value5) & value5;
		lock (gate)
		{
			packetClose = Scale(value);
			packetOpen = Scale(value2);
			packetActive1 = flag;
			packetActive2 = flag2;
			packetConnected = flag3;
			packet = true;
		}
	}

	private static int Scale(float value)
	{
		if (value <= 1.5f)
		{
			return Mathf.Clamp(Mathf.RoundToInt(value * 255f), 0, 255);
		}
		return Mathf.Clamp(Mathf.RoundToInt(value), 0, 255);
	}

	private static bool TryFlag(string json, string key, out bool value)
	{
		value = false;
		if (!Seek(json, key, out var i))
		{
			return false;
		}
		if (Starts(json, i, "true"))
		{
			value = true;
			return true;
		}
		if (Starts(json, i, "false"))
		{
			value = false;
			return true;
		}
		if (TryNumAt(json, i, out var value2))
		{
			value = value2 >= 0.5f;
			return true;
		}
		return false;
	}

	private static bool TryNum(string json, string key, out float value)
	{
		value = 0f;
		if (Seek(json, key, out var i))
		{
			return TryNumAt(json, i, out value);
		}
		return false;
	}

	private static bool Seek(string json, string key, out int i)
	{
		i = json.IndexOf("\"" + key + "\"", StringComparison.Ordinal);
		if (i < 0)
		{
			return false;
		}
		i = json.IndexOf(':', i);
		if (i < 0)
		{
			return false;
		}
		i++;
		while (i < json.Length && char.IsWhiteSpace(json[i]))
		{
			i++;
		}
		return i < json.Length;
	}

	private static bool TryNumAt(string json, int i, out float value)
	{
		value = 0f;
		int num = i;
		while (i < json.Length && (char.IsDigit(json[i]) || json[i] == '.' || json[i] == '-'))
		{
			i++;
		}
		if (i == num)
		{
			return false;
		}
		return float.TryParse(json.Substring(num, i - num), NumberStyles.Float, CultureInfo.InvariantCulture, out value);
	}

	private static bool Starts(string json, int i, string word)
	{
		if (i + word.Length <= json.Length)
		{
			return string.Compare(json, i, word, 0, word.Length, StringComparison.OrdinalIgnoreCase) == 0;
		}
		return false;
	}

	public void Dispose()
	{
		alive = false;
		if (udp != null)
		{
			udp.Close();
			udp = null;
		}
	}
}
#endif
