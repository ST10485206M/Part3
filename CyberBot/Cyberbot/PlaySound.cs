using System;
using System.IO;
using System.Media;

namespace Cyberbot
{
    public class PlaySound : IDisposable
    {
        private SoundPlayer? player;

        /// <summary>
        /// Plays a standard .wav audio file safely.
        /// </summary>
        /// <param name="soundFileName">The name of the wav file (e.g., "awareness.wav")</param>
        public void Start(string soundFileName)
        {
            try
            {
                // Checks if the audio file exists before attempting to play it
                if (File.Exists(soundFileName))
                {
                    player = new SoundPlayer(soundFileName);
                    player.Play(); // Plays asynchronously so the UI stays smooth
                }
                else
                {
                    // Fails silently in the background if the file is missing 
                    // so your entire program doesn't crash on startup.
                    System.Diagnostics.Debug.WriteLine($"Audio file not found at: {Path.GetFullPath(soundFileName)}");
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error playing sound: {ex.Message}");
            }
        }

        /// <summary>
        /// Cleans up the audio player resources when the application closes.
        /// </summary>
        public void Dispose()
        {
            if (player != null)
            {
                player.Stop();
                player.Dispose();
                player = null;
            }
        }
    }
}