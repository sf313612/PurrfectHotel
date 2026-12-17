using System;
using UnityEngine;

// Holds the audio clips. Slots may be left empty: AudioSystem just warns once and stays silent.
[CreateAssetMenu(menuName = "PurrfectHotel/Audio Bank", fileName = "AudioBank")]
public class AudioBank : ScriptableObject
{
    [Serializable]
    public struct Entry
    {
        public SfxId id;
        public AudioClip clip;
    }

    public Entry[] sfx;
    public AudioClip music;

    public AudioClip Get(SfxId id)
    {
        if (sfx == null) return null;
        foreach (var e in sfx)
            if (e.id == id) return e.clip;
        return null;
    }
}
