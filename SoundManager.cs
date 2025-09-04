using System;
using System.IO;
using System.Media;
using System.Threading.Tasks;

namespace VALHUB
{
    public static class SoundManager
    {
        private static SoundPlayer? _hoverSound;
        private static SoundPlayer? _clickSound;
        
        static SoundManager()
        {
            InitializeSounds();
        }
        
        private static void InitializeSounds()
        {
            try
            {
                // Use absolute paths as specified by user
                string hoverSoundPath = @"C:\Users\dezni\Desktop\@ＶＴー Sωıft #project VALHUB v1.2\@ＶＴー Sωıft #project VALHUB v1.2\src\sounds\hover.wav";
                string clickSoundPath = @"C:\Users\dezni\Desktop\@ＶＴー Sωıft #project VALHUB v1.2\@ＶＴー Sωıft #project VALHUB v1.2\src\sounds\click.wav";
                
                if (File.Exists(hoverSoundPath))
                {
                    _hoverSound = new SoundPlayer(hoverSoundPath);
                    _hoverSound.Load();
                }
                
                if (File.Exists(clickSoundPath))
                {
                    _clickSound = new SoundPlayer(clickSoundPath);
                    _clickSound.Load();
                }
            }
            catch
            {
                // Fallback to null if loading fails
                _hoverSound = null;
                _clickSound = null;
            }
        }
        
        public static void PlayHoverSound()
        {
            // Hover sounds removed per user request
        }
        
        public static void PlayClickSound()
        {
            Task.Run(() =>
            {
                try
                {
                    if (_clickSound != null)
                    {
                        _clickSound.Play();
                    }
                    else
                    {
                        // Fallback to beep
                        Console.Beep(1000, 50);
                    }
                }
                catch
                {
                    // Ignore sound errors
                }
            });
        }
        
        public static void PlayNavigationSound()
        {
            Task.Run(() =>
            {
                try
                {
                    // Smooth navigation - ascending tone
                    Console.Beep(600, 30);
                    System.Threading.Thread.Sleep(5);
                    Console.Beep(800, 40);
                }
                catch
                {
                    // Ignore sound errors
                }
            });
        }
        
        public static void PlayWeaponSelectSound()
        {
            Task.Run(() =>
            {
                try
                {
                    if (_clickSound != null)
                    {
                        _clickSound.Play();
                    }
                    else
                    {
                        // Fallback to beep
                        Console.Beep(600, 20);
                    }
                }
                catch
                {
                    // Ignore sound errors
                }
            });
        }
        
        public static void PlayErrorSound()
        {
            Task.Run(() =>
            {
                try
                {
                    // Error sound - descending tone
                    Console.Beep(600, 80);
                    System.Threading.Thread.Sleep(20);
                    Console.Beep(400, 120);
                }
                catch
                {
                    // Ignore sound errors
                }
            });
        }
        
        public static void PlaySuccessSound()
        {
            Task.Run(() =>
            {
                try
                {
                    // Success sound - triumphant ascending
                    Console.Beep(800, 40);
                    System.Threading.Thread.Sleep(10);
                    Console.Beep(1000, 50);
                    System.Threading.Thread.Sleep(10);
                    Console.Beep(1200, 60);
                }
                catch
                {
                    // Ignore sound errors
                }
            });
        }
    }
}
