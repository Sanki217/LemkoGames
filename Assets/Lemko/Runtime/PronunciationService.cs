using UnityEngine;
namespace Lemko
{
    [RequireComponent(typeof(AudioSource))]
    public sealed class PronunciationService : MonoBehaviour
    {
        AudioSource source;
        AudioSource Source => source ? source : (source = GetComponent<AudioSource>());
        public bool IsSpeaking => !Source.mute && Source.volume>0 && AudioListener.volume>0 && Source.isPlaying;
        public void SetVolume(float volume) { Source.volume=Mathf.Clamp01(volume); }
        public void SetMuted(bool muted) { Source.mute = muted; if (muted) Stop(); }
        public void Play(AudioClip clip) { Stop(); if (clip) { Source.clip = clip; Source.Play(); } }
        public void Stop() => Source.Stop();
        void OnDisable() => Stop();
    }
}
