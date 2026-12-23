using System;
using UnityEngine;

[Serializable]
public sealed class MusicContext
{
    public string Id;
    public string DisplayName;
    public AudioClip Clip;
    public float LoopStart;
    public float LoopEnd;
    [Range(0, 4)] public float CrossfadeSeconds;

    public bool Seamless => Clip != null && Clip.length > 0 && LoopStart >= 0 &&
        LoopEnd > LoopStart + 1 && CrossfadeSeconds > 0.05f;
}

[CreateAssetMenu(menuName = "Aetheria/Music Library")]
public sealed class MusicLibrary : ScriptableObject
{
    public MusicContext[] Contexts = Array.Empty<MusicContext>();

    public MusicContext Find(string id)
    {
        if (Contexts == null || string.IsNullOrEmpty(id)) return null;
        foreach (var context in Contexts)
            if (context != null && context.Clip != null && string.Equals(context.Id, id, StringComparison.Ordinal))
                return context;
        return null;
    }
}
