using System;
using System.Collections.Generic;
using System.IO;
using System.Media;
using System.Text;

namespace TicTacToe
{
    // Sound effects. They are made in code (no audio files are needed):
    // every sound is a list of notes that is turned into a WAV file in memory.
    public static class Sound
    {
        public static bool Enabled = true;

        private const int SampleRate = 22050;

        // Each sound: volume, then pairs of (frequency in Hz, length in ms)
        public static readonly SoundPlayer Click    = Make(0.20, 1200, 30);
        public static readonly SoundPlayer Tick     = Make(0.25, 1500, 25);
        public static readonly SoundPlayer PlaceX   = Make(0.35, 784, 55, 1047, 75);
        public static readonly SoundPlayer PlaceO   = Make(0.35, 523, 55, 392, 85);
        public static readonly SoundPlayer Error    = Make(0.40, 196, 90, 147, 130);
        public static readonly SoundPlayer Hint     = Make(0.25, 1319, 70, 1760, 120);
        public static readonly SoundPlayer Undo     = Make(0.30, 659, 50, 523, 80);
        public static readonly SoundPlayer NewRound = Make(0.25, 392, 60, 523, 60, 659, 100);
        public static readonly SoundPlayer Win      = Make(0.40, 523, 100, 659, 100, 784, 100, 1047, 150, 784, 90, 1047, 420);
        public static readonly SoundPlayer Lose     = Make(0.35, 392, 180, 349, 180, 311, 200, 262, 450);
        public static readonly SoundPlayer Draw     = Make(0.30, 523, 140, 494, 140, 523, 300);

        public static void Play(SoundPlayer sound)
        {
            if (!Enabled || sound == null) return;
            try
            {
                sound.Play(); // plays in the background, the game does not wait
            }
            catch (Exception)
            {
                // no sound device: the game simply stays silent
            }
        }

        private static SoundPlayer Make(double volume, params double[] notes)
        {
            try
            {
                List<short> samples = new List<short>();
                for (int i = 0; i + 1 < notes.Length; i += 2)
                {
                    AddNote(samples, notes[i], notes[i + 1], volume);
                }

                MemoryStream stream = new MemoryStream();
                WriteWav(stream, samples);
                stream.Position = 0;
                SoundPlayer player = new SoundPlayer(stream);
                player.Load();
                return player;
            }
            catch (Exception)
            {
                return null;
            }
        }

        // One note: a sine wave with some harmonics and a soft start and end
        private static void AddNote(List<short> samples, double frequency, double milliseconds, double volume)
        {
            int count = (int)(SampleRate * milliseconds / 1000);
            for (int i = 0; i < count; i++)
            {
                double t = (double)i / SampleRate;
                double part = (double)i / count;                     // 0..1 through the note
                double attack = Math.Min(1, i / (SampleRate * 0.005)); // 5 ms fade in
                double envelope = attack * Math.Exp(-2.5 * part) * (1 - part);

                double wave = Math.Sin(2 * Math.PI * frequency * t)
                            + 0.35 * Math.Sin(4 * Math.PI * frequency * t)
                            + 0.15 * Math.Sin(6 * Math.PI * frequency * t);
                samples.Add((short)(wave / 1.5 * envelope * volume * short.MaxValue));
            }
        }

        // Writes a standard 16-bit mono PCM WAV file
        private static void WriteWav(Stream stream, List<short> samples)
        {
            BinaryWriter w = new BinaryWriter(stream);
            int dataSize = samples.Count * 2;

            w.Write(Encoding.ASCII.GetBytes("RIFF"));
            w.Write(36 + dataSize);
            w.Write(Encoding.ASCII.GetBytes("WAVE"));
            w.Write(Encoding.ASCII.GetBytes("fmt "));
            w.Write(16);                 // size of the format block
            w.Write((short)1);           // PCM
            w.Write((short)1);           // mono
            w.Write(SampleRate);
            w.Write(SampleRate * 2);     // bytes per second
            w.Write((short)2);           // bytes per sample
            w.Write((short)16);          // bits per sample
            w.Write(Encoding.ASCII.GetBytes("data"));
            w.Write(dataSize);
            foreach (short s in samples)
            {
                w.Write(s);
            }
            w.Flush(); // the writer is not closed, so the stream stays open
        }
    }
}
