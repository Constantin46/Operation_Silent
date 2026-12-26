using System;
using System.Collections.Generic;
using UnityEngine;

namespace Silencio
{
    public enum Cue { Click, Hide, Radio, Collect, Switch, Alert, Clear, Lose, Locked }

    public sealed class SoundRack : MonoBehaviour
    {
        static SoundRack current;
        readonly List<AudioClip> temporary = new List<AudioClip>();
        readonly AudioClip[] sounds = new AudioClip[9];
        AudioSource music, fx;
        public static float Music => current.music.volume;
        public static float Effects => current.fx.volume;

        public static void StartAudio()
        {
            if (current != null) return;
            var hub = new GameObject("Audio");
            DontDestroyOnLoad(hub);
            current = hub.AddComponent<SoundRack>();
            current.Init();
        }

        void Init()
        {
            music = gameObject.AddComponent<AudioSource>();
            fx = gameObject.AddComponent<AudioSource>();
            music.loop = true;
            music.volume = PlayerPrefs.GetFloat("music", .42f);
            fx.volume = PlayerPrefs.GetFloat("fx", .7f);
            music.clip = GetClip("Fondo", 16, -1);
            for (int i = 0; i < sounds.Length; i++)
                sounds[i] = GetClip(((Cue)i).ToString(), i >= 6 ? .76f : i == 2 ? .56f : .19f, i);
            music.Play();
        }

        public static void Play(Cue cue) => current.fx.PlayOneShot(current.sounds[(int)cue]);
        public static void Volumes(float score, float effects)
        {
            current.music.volume = score;
            current.fx.volume = effects;
            PlayerPrefs.SetFloat("music", score);
            PlayerPrefs.SetFloat("fx", effects);
        }

        // Sintetizador de prueba: primero busca el clip definitivo con el mismo nombre.
        AudioClip GetClip(string id, float duration, int type)
        {
            var external = Resources.Load<AudioClip>("Sonido/" + id);
            if (external != null) return external;
            const int rate = 22050;
            var samples = new float[Mathf.RoundToInt(duration*rate)];
            float[] pitches = { 720, 245, 385, 670, 490, 930, 392, 242, 149 };
            float[] bass = { 55, 55, 65.406f, 49, 55, 41.203f, 49, 49 };
            double angle = 0;
            var noise = new System.Random(46);
            for (int i=0; i<samples.Length; i++)
            {
                double t = (double)i/rate, u = t/duration;
                if (type < 0)
                {
                    double note = bass[(int)(t/2)], beat = t % .5;
                    double pad = Math.Sin(Math.PI*(t%2)/2);
                    double low = Math.Sin(2*Math.PI*note*t) + .43*Math.Sin(3*Math.PI*note*t);
                    double pulse = Math.Sin(2*Math.PI*note*2*beat)*Math.Exp(-beat*10);
                    double tick = (noise.NextDouble()-.5)*Math.Exp(-70*((t+.25)%.5));
                    samples[i] = (float)(.17*pad*low + .15*pulse + .07*tick);
                }
                else
                {
                    double hz = pitches[type];
                    if (type == 6 || type == 3) hz *= Math.Pow(2, Math.Floor(u*3)/3);
                    if (type == 7 || type == 1) hz *= 1 - u*.65;
                    if (type == 5 || type == 2) hz *= 1 + .26*Math.Sin(t*57);
                    angle += 2*Math.PI*hz/rate;
                    double env = Math.Min(1, t*250)*Math.Pow(1-u, 1.6);
                    double value = Math.Sin(angle) + .18*Math.Sin(2*angle);
                    if (type == 2) value += .65*(noise.NextDouble()-.5);
                    samples[i] = (float)(.39*value*env);
                }
            }
            var clip = AudioClip.Create(id, samples.Length, 1, rate, false);
            clip.SetData(samples, 0);
            temporary.Add(clip);
            return clip;
        }

        void OnDestroy()
        {
            foreach (var clip in temporary) Destroy(clip);
            if (current == this) current = null;
        }
    }
}
