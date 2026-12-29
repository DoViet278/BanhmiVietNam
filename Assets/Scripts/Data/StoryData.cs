using System;
using UnityEngine;

namespace BanhMi
{
    [Serializable]
    public class DialogueLine
    {
        [Tooltip("Name and portrait come from the character asset.")]
        public CustomerData speaker;
        public bool happy;
        [TextArea, Tooltip("{money} is replaced by the amount that belongs to the scene.")]
        public string text;
    }

    /// <summary>All texts of the introduction and tutorial, in the order they are used.</summary>
    [CreateAssetMenu(fileName = "Story", menuName = "Banh Mi/Story")]
    public class StoryData : ScriptableObject
    {
        [Header("Introduction")]
        [TextArea] public string welcomeText;
        public DialogueLine[] afterWelcome;
        [TextArea] public string capitalText;

        [Header("Shopping")]
        public DialogueLine[] shopIntro;
        public DialogueLine[] shopList;
        public DialogueLine[] shopBuy;
        public DialogueLine[] shopDone;

        [Header("First customer")]
        public DialogueLine[] firstCustomer;
        public DialogueLine[] spreading;
        public DialogueLine[] placing;
        public DialogueLine[] cutting;
        public DialogueLine[] serving;

        [Header("First sale")]
        public DialogueLine[] firstSale;
        public DialogueLine[] restocking;

        [Header("Out of money")]
        public DialogueLine[] rescue;
    }
}
