using UnityEngine;

namespace Frenix
{
    /// <summary>Pengaturan pemain yang disimpan di PlayerPrefs.</summary>
    public static class Prefs
    {
        public static int Quality { get { return PlayerPrefs.GetInt("fb_quality", 1); } set { PlayerPrefs.SetInt("fb_quality", value); } }
        public static int TimeOfDay { get { return PlayerPrefs.GetInt("fb_time", 0); } set { PlayerPrefs.SetInt("fb_time", value); } }
        public static int Boat { get { return PlayerPrefs.GetInt("fb_boat", 0); } set { PlayerPrefs.SetInt("fb_boat", value); } }
        public static int Waves { get { return PlayerPrefs.GetInt("fb_wave", 1); } set { PlayerPrefs.SetInt("fb_wave", value); } }
        public static int Volume { get { return PlayerPrefs.GetInt("fb_vol", 2); } set { PlayerPrefs.SetInt("fb_vol", value); } }
        public static void Save() { PlayerPrefs.Save(); }
    }
}
