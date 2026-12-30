using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

namespace BanhMi
{
    /// <summary>
    /// Routes ingredient drags to the mechanic that handles them and blocks input while serving.
    /// It contains no cooking rules itself.
    /// </summary>
    public class CookingInteractionManager : MonoBehaviour
    {
        [SerializeField] private CookingManager cooking;
        [SerializeField] private DragCoordinator drags;
        [SerializeField] private GameSoundPlayer sounds;
        [SerializeField] private IngredientDragReceiver[] receivers = Array.Empty<IngredientDragReceiver>();

        private IngredientDragReceiver current;
        private readonly HashSet<object> pauseOwners = new HashSet<object>();

        /// <summary>True while a full-screen window is open; nothing cooks or burns meanwhile.</summary>
        public bool IsPaused => pauseOwners.Count > 0;

        public CookingStation Station { get; private set; }

        public event Action<CookingStation> StationChanged;
        /// <summary>A short instruction for the player.</summary>
        public event Action<string> HintRequested;
        /// <summary>Raised when the player finished a hand movement, with the ingredient that was worked on.</summary>
        public event Action<CookingAction, IngredientData> ActionCompleted;

        private void OnEnable()
        {
            cooking.SandwichCompleted += HandleSandwichCompleted;
            cooking.SandwichCleared += HandleSandwichCleared;
        }

        private void OnDisable()
        {
            cooking.SandwichCompleted -= HandleSandwichCompleted;
            cooking.SandwichCleared -= HandleSandwichCleared;
        }

        public void ShowStation(CookingStation station)
        {
            if (Station == station) return;
            Station = station;
            StationChanged?.Invoke(station);
        }

        /// <summary>Each window pauses for itself, so closing one never resumes the kitchen under another.</summary>
        public void SetPaused(object owner, bool paused)
        {
            if (paused) pauseOwners.Add(owner);
            else pauseOwners.Remove(owner);
            if (paused) drags.CancelActive();
        }

        public void PlaySound(GameSound sound) => sounds.Play(sound);

        public void SetOvenSound(bool running) => sounds.SetOvenRunning(running);

        public void ShowHint(string message) => HintRequested?.Invoke(message);

        /// <summary>Called by the mechanics.</summary>
        public void ReportAction(CookingAction action, IngredientData ingredient) => ActionCompleted?.Invoke(action, ingredient);

        public void ShowTapHint(IngredientData ingredient)
        {
            IngredientDragReceiver receiver = FindReceiver(ingredient);
            if (receiver != null && !cooking.IsLocked) ShowHint(receiver.GetHint(ingredient));
        }

        public bool BeginIngredientDrag(IngredientData ingredient, PointerEventData pointer)
        {
            current = FindReceiver(ingredient);
            return current != null && current.BeginIngredientDrag(ingredient, pointer);
        }

        public void MoveIngredientDrag(PointerEventData pointer) => current.MoveIngredientDrag(pointer);

        public void EndIngredientDrag(PointerEventData pointer) => current.EndIngredientDrag(pointer);

        public void CancelIngredientDrag() => current.CancelIngredientDrag();

        private IngredientDragReceiver FindReceiver(IngredientData ingredient)
        {
            foreach (IngredientDragReceiver receiver in receivers)
            {
                if (receiver.CanHandle(ingredient)) return receiver;
            }
            Debug.LogWarning($"No cooking mechanic handles {ingredient.name}.", ingredient);
            return null;
        }

        private void HandleSandwichCompleted()
        {
            drags.Blocked = true;
            ShowStation(CookingStation.Sandwich);
        }

        private void HandleSandwichCleared()
        {
            drags.CancelActive();
            drags.Blocked = false;
        }
    }
}
