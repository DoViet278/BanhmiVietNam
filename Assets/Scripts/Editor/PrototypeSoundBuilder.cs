using UnityEditor;
using UnityEngine;

namespace BanhMi.EditorTools
{
    /// <summary>Default clips and volumes.</summary>
    public static class PrototypeSoundBuilder
    {
        public static SoundLibrary Build()
        {
            var library = PrototypeDataBuilder.LoadOrCreate<SoundLibrary>("Audio/SoundLibrary");
            Wiring.Set(library, ("kitchenMusic", Clip("Music/music_kitchen")), ("marketMusic", Clip("Music/music_shop")),
                ("eventMusic", Clip("Music/music_festival")), ("streetAmbience", Clip("Music/street_ambience")),
                ("musicVolume", 0.45f), ("ambienceVolume", 0.35f), ("fadeDuration", 0.8f));

            // Sound, clip, volume, pitch variation, shortest interval. Frequent sounds are quieter and vary more.
            PrototypeQualityBuilder.Fill(library, "entries", new[]
            {
                (GameSound.PickUp, "Cooking/pick_up", 0.7f, 0.06f, 0.05f),
                (GameSound.Place, "Cooking/place", 0.85f, 0.06f, 0.05f),
                (GameSound.Remove, "Cooking/remove", 0.75f, 0.05f, 0.05f),
                (GameSound.OvenStart, "Cooking/oven_start", 0.85f, 0f, 0.1f),
                (GameSound.ToastReady, "Cooking/toast_ready", 0.85f, 0f, 0.1f),
                (GameSound.ToastBurnt, "Cooking/toast_burnt", 0.85f, 0f, 0.1f),
                (GameSound.KnifeLoad, "Cooking/knife_load", 0.7f, 0.05f, 0.1f),
                (GameSound.Spread, "Cooking/spread", 0.65f, 0.08f, 0.16f),
                (GameSound.SqueezeSauce, "Cooking/squeeze_sauce", 0.7f, 0.08f, 0.22f),
                (GameSound.Cut, "Cooking/cut", 0.85f, 0.06f, 0.04f),
                (GameSound.CutMissed, "Cooking/cut_missed", 0.7f, 0.04f, 0.15f),
                (GameSound.OvenLoop, "Cooking/oven_loop", 0.55f, 0f, 0f),
                (GameSound.ScoreExcellent, "Result/score_excellent", 0.85f, 0f, 0.3f),
                (GameSound.ScoreGood, "Result/score_good", 0.85f, 0f, 0.3f),
                (GameSound.ScoreAverage, "Result/score_average", 0.85f, 0f, 0.3f),
                (GameSound.ScorePoor, "Result/score_poor", 0.8f, 0f, 0.3f),
                (GameSound.Star, "Result/star", 0.7f, 0f, 0.05f),
                (GameSound.Coins, "Result/coins", 0.8f, 0.03f, 0.1f),
                (GameSound.CustomerArrive, "Customers/customer_arrive", 0.7f, 0f, 0.3f),
                (GameSound.CustomerHappy, "Customers/customer_happy", 0.7f, 0.05f, 0.3f),
                (GameSound.CustomerSad, "Customers/customer_sad", 0.7f, 0.05f, 0.3f),
                (GameSound.DayOpen, "Customers/day_open", 0.85f, 0f, 0.5f),
                (GameSound.DayEnd, "Customers/day_end", 0.85f, 0f, 0.5f),
                (GameSound.ButtonTap, "Interface/button_tap", 0.7f, 0.03f, 0.04f),
                (GameSound.WindowOpen, "Interface/window_open", 0.7f, 0f, 0.1f),
                (GameSound.WindowClose, "Interface/window_close", 0.7f, 0f, 0.1f),
                (GameSound.Error, "Interface/error", 0.75f, 0f, 0.4f),
                (GameSound.Purchase, "Interface/purchase", 0.85f, 0f, 0.1f),
                (GameSound.Notice, "Interface/notice", 0.65f, 0f, 0.3f),
                (GameSound.RecipeUnlocked, "Rewards/recipe_unlocked", 0.85f, 0f, 0.5f),
                (GameSound.LevelUp, "Rewards/level_up", 0.85f, 0f, 0.5f),
                (GameSound.Upgrade, "Rewards/upgrade", 0.85f, 0f, 0.5f),
                (GameSound.MissionDone, "Rewards/mission_done", 0.8f, 0f, 0.3f),
                (GameSound.RegularFriend, "Rewards/regular_friend", 0.8f, 0f, 0.3f),
                (GameSound.EventAnnounced, "Rewards/event_announce", 0.8f, 0f, 0.5f)
            }, (item, value) =>
            {
                item.FindPropertyRelative("sound").intValue = (int)value.Item1;
                item.FindPropertyRelative("clip").objectReferenceValue = Clip(value.Item2);
                item.FindPropertyRelative("volume").floatValue = value.Item3;
                item.FindPropertyRelative("pitchVariation").floatValue = value.Item4;
                item.FindPropertyRelative("minimumInterval").floatValue = value.Item5;
            });
            return library;
        }

        private static AudioClip Clip(string path)
        {
            string fullPath = "Assets/Audio/" + path + ".wav";
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(fullPath);
            return clip != null ? clip : throw new System.InvalidOperationException("Missing sound " + fullPath);
        }
    }
}
