#if false
public sealed class GestureSense
{
	public readonly ChannelWatch A = new ChannelWatch();

	public readonly ChannelWatch B = new ChannelWatch();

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

	public void Tick(float a, float b, float dt)
	{
		A.Tick(a, dt);
		B.Tick(b, dt);
	}

	public void Clear()
	{
		A.Clear();
		B.Clear();
	}
}
#endif
