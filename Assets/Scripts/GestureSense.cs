/// <summary>Пара ChannelWatch для каналов A и B плюс общий признак покоя.</summary>
/// <remarks>Создаётся один раз в TrailGame и тикается каждый кадр игрового режима.</remarks>
public sealed class GestureSense
{
	public readonly ChannelWatch A = new ChannelWatch();

	public readonly ChannelWatch B = new ChannelWatch();

	/// <summary>Оба канала в покое (AtRest) - условие старта бита.</summary>
	public bool Resting
	{
		get
		{
			if (A.AtRest)
			{
				return B.AtRest;
			}
			return false;
		}
	}

	/// <summary>Тикает оба канала за один вызов.</summary>
	/// <param name="a">Калиброванное значение канала A.</param>
	/// <param name="b">Калиброванное значение канала B.</param>
	/// <param name="dt">Дельта времени в секундах.</param>
	public void Tick(float a, float b, float dt)
	{
		A.Tick(a, dt);
		B.Tick(b, dt);
	}

	/// <summary>Сбрасывает оба канала - вызывать после пауз и закрытых панелей.</summary>
	public void Clear()
	{
		A.Clear();
		B.Clear();
	}
}
