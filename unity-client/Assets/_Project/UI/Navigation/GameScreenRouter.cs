using System;
using System.Collections.Generic;
using UnityEngine;

namespace TheLastEvidence.UI.Navigation
{
    public enum GameScreenId
    {
        Splash = 0,
        Login = 1,
        Registration = 2,
        MainMenu = 3,
        PlayerProfile = 4,
        CharacterSelection = 5,
        CharacterCustomization = 6,
        Inventory = 7,
        GameModeSelection = 8,
        Matchmaking = 9,
        MultiplayerLobby = 10,
        RoleReveal = 11,
        Loading = 12,
        InGameHud = 13,
        EvidenceInventory = 14,
        ForensicMachine = 15,
        SuspectRanking = 16,
        FinalAccusation = 17,
        ExtractionAlert = 18,
        MatchResult = 19,
        Leaderboard = 20,
        Achievements = 21,
        Settings = 22,
        Friends = 23,
        PrivateRoom = 24
    }

    [Serializable]
    public sealed class ScreenBindingEntry
    {
        public GameScreenId screenId;
        public GameObject screenRoot;
    }

    /// <summary>
    /// Centralized back-stack router across all 25 required game screens.
    /// </summary>
    public sealed class GameScreenRouter : MonoBehaviour
    {
        [SerializeField] private GameScreenId initialScreen = GameScreenId.Splash;
        [SerializeField] private List<ScreenBindingEntry> bindings = new List<ScreenBindingEntry>();

        private readonly Stack<GameScreenId> _history = new Stack<GameScreenId>();
        private bool _initialized;

        public GameScreenId CurrentScreen { get; private set; }
        public int HistoryCount => _history.Count;

        public event Action<GameScreenId, GameScreenId> ScreenChanged;

        private void Awake()
        {
            InitializeIfNeeded();
        }

        public void RegisterBinding(GameScreenId screenId, GameObject root)
        {
            for (int i = 0; i < bindings.Count; i++)
            {
                if (bindings[i].screenId == screenId)
                {
                    bindings[i].screenRoot = root;
                    return;
                }
            }

            bindings.Add(new ScreenBindingEntry { screenId = screenId, screenRoot = root });
        }

        public void NavigateTo(GameScreenId targetScreen, bool pushCurrentToHistory = true)
        {
            InitializeIfNeeded();

            if (targetScreen == CurrentScreen)
            {
                ApplyScreenVisibility(targetScreen);
                return;
            }

            GameScreenId previous = CurrentScreen;
            if (pushCurrentToHistory)
            {
                _history.Push(previous);
            }

            CurrentScreen = targetScreen;
            ApplyScreenVisibility(targetScreen);
            ScreenChanged?.Invoke(previous, targetScreen);
        }

        public void ClearHistoryAndNavigate(GameScreenId targetScreen)
        {
            _history.Clear();
            _initialized = true;
            GameScreenId previous = CurrentScreen;
            CurrentScreen = targetScreen;
            ApplyScreenVisibility(targetScreen);
            ScreenChanged?.Invoke(previous, targetScreen);
        }

        public bool TryGoBack()
        {
            InitializeIfNeeded();

            if (_history.Count == 0)
            {
                return false;
            }

            GameScreenId previous = CurrentScreen;
            GameScreenId target = _history.Pop();
            CurrentScreen = target;
            ApplyScreenVisibility(target);
            ScreenChanged?.Invoke(previous, target);
            return true;
        }

        private void InitializeIfNeeded()
        {
            if (_initialized)
            {
                return;
            }

            _initialized = true;
            CurrentScreen = initialScreen;
            ApplyScreenVisibility(CurrentScreen);
        }

        private void ApplyScreenVisibility(GameScreenId activeScreen)
        {
            for (int i = 0; i < bindings.Count; i++)
            {
                ScreenBindingEntry entry = bindings[i];
                if (entry != null && entry.screenRoot != null)
                {
                    entry.screenRoot.SetActive(entry.screenId == activeScreen);
                }
            }
        }
    }
}
