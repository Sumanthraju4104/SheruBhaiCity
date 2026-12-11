using System.Collections.Generic;
using UnityEngine;

namespace SheruBhai
{
    /// <summary>Sheru's spoken lines (Assets/Resources/Audio/Dialogue). One line at a time, and the same line waits a while before repeating.</summary>
    public static class Dialogue
    {
        public const string Died = "died_hyena", Fun = "fun", Go = "go", FinishHyena = "finish_hyena", DontDoThat = "dont_do_that";
        const float Cooldown = 20f;
        static readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        static readonly Dictionary<string, float> nextAt = new Dictionary<string, float>();
        static float busyUntil;

        public static void Say(string name)
        {
            float now = Time.unscaledTime;
            if (now < busyUntil) return;                                   // another line is still talking
            if (nextAt.TryGetValue(name, out float t) && now < t) return;  // this line was said recently
            if (!clips.TryGetValue(name, out var clip) || clip == null)
            {
                clip = Resources.Load<AudioClip>("Audio/Dialogue/" + name);
                clips[name] = clip;
            }
            if (clip == null) return;
            nextAt[name] = now + Cooldown;
            busyUntil = now + clip.length;
            var cam = Camera.main;
            AudioSource.PlayClipAtPoint(clip, cam != null ? cam.transform.position : Vector3.zero, 1f);
        }
    }
}
