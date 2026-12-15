using System.Text.RegularExpressions;
using UnityEngine;

namespace EntreLasSombras
{
    public enum PlayableCharacter
    {
        Chico = 0,
        Chica = 1,
    }

    /// <summary>
    /// Character and name confirmed in CharacterCreation, read by the chapter screen.
    /// Kept in memory only: nothing is written to disk here, so a previous save (and "Continuar")
    /// stays exactly as it was until the game itself saves the new run.
    /// </summary>
    public static class NewGameSession
    {
        public const int MaxNameLength = 16;

        public static bool IsConfirmed { get; private set; }
        public static PlayableCharacter Character { get; private set; }
        public static string PlayerName { get; private set; }

        /// <summary>Provisional names used when the field is left empty.</summary>
        public static string DefaultName(PlayableCharacter c) => c == PlayableCharacter.Chico ? "Mateo" : "Lucía";

        public static string DisplayName(PlayableCharacter c) => c == PlayableCharacter.Chico ? "Chico" : "Chica";

        /// <summary>Trims and collapses spaces; an empty result falls back to the character's default name.</summary>
        public static string ResolveName(PlayableCharacter c, string typed)
        {
            string n = Regex.Replace(typed ?? "", @"\s+", " ").Trim();
            if (n.Length > MaxNameLength) n = n.Substring(0, MaxNameLength).TrimEnd();
            return n.Length == 0 ? DefaultName(c) : n;
        }

        public static void Confirm(PlayableCharacter c, string typedName)
        {
            Character = c;
            PlayerName = ResolveName(c, typedName);
            IsConfirmed = true;
            Debug.Log($"[NewGameSession] Confirmado: {DisplayName(c)} \"{PlayerName}\"");
        }

        public static void Clear()
        {
            IsConfirmed = false;
            PlayerName = null;
            Character = PlayableCharacter.Chico;
        }

#if UNITY_EDITOR
        // Static state survives in the editor when domain reload is off; start every play session clean.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetOnPlay() => Clear();
#endif
    }
}
