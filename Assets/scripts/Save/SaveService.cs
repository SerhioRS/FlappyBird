using UnityEngine;

namespace Game.Save
{
    public static class SaveService
    {
        private const string KEY_LEVEL = "Save_Level";
        private const string KEY_EXP = "Save_Exp";
        private const string KEY_MONEY = "Save_Money";
        private const string KEY_DMG = "Save_DmgBonus";
        private const string KEY_FIRERATE = "Save_FireRateBonus";

        public static void Save(int level, float exp, int money, float dmgBonus, float fireRateBonus)
        {
            PlayerPrefs.SetInt(KEY_LEVEL, level);
            PlayerPrefs.SetFloat(KEY_EXP, exp);
            PlayerPrefs.SetInt(KEY_MONEY, money);
            PlayerPrefs.SetFloat(KEY_DMG, dmgBonus);
            PlayerPrefs.SetFloat(KEY_FIRERATE, fireRateBonus);
            PlayerPrefs.Save();
        }

        public static int GetLevel() => PlayerPrefs.GetInt(KEY_LEVEL, 1);
        public static float GetExp() => PlayerPrefs.GetFloat(KEY_EXP, 0f);
        public static int GetMoney() => PlayerPrefs.GetInt(KEY_MONEY, 0);
        public static float GetDmgBonus() => PlayerPrefs.GetFloat(KEY_DMG, 0f);
        public static float GetFireRateBonus() => PlayerPrefs.GetFloat(KEY_FIRERATE, 0f);

        public static void Clear()
        {
            PlayerPrefs.DeleteKey(KEY_LEVEL);
            PlayerPrefs.DeleteKey(KEY_EXP);
            PlayerPrefs.DeleteKey(KEY_MONEY);
            PlayerPrefs.DeleteKey(KEY_DMG);
            PlayerPrefs.DeleteKey(KEY_FIRERATE);
        }
    }
}