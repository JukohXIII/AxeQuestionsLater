using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

public class CardOfferPanel : MonoBehaviour
{
    [SerializeField] private CardButton[] slots;
    private const float PickDelay = 0.6f;
    private float openedAt;
    private PlayerInput player;

    public void Open(List<CardDefinition> offer)
    {
        if (offer.Count == 0) return;

        gameObject.SetActive(true);
        AudioManager.Play(Sfx.CardOpen);
        openedAt = Time.unscaledTime;

        int[] used = SlotsFor(offer.Count);
        for (int i = 0; i < slots.Length; i++)
        {
            int offerIndex = System.Array.IndexOf(used, i);
            SetSlotVisible(slots[i], offerIndex >= 0);
            if (offerIndex >= 0) slots[i].Bind(offer[offerIndex], Choose);
        }

        var names = new List<string>();
        foreach (var c in offer) names.Add(c.name);
        PlaytestLog.Mark("cards_offered", string.Join("|", names));

        LockPlayer();

        EventSystem.current.SetSelectedGameObject(null);
        EventSystem.current.SetSelectedGameObject(slots[used[0]].gameObject);
    }

    // The three slots always take their place in the layout: unused ones are only hidden
    static int[] SlotsFor(int count) => count switch
    {
        1 => new[] { 1 },
        2 => new[] { 0, 2 },
        _ => new[] { 0, 1, 2 }
    };

    static void SetSlotVisible(CardButton slot, bool visible)
    {
        slot.gameObject.SetActive(true);
        var group = slot.GetComponent<CanvasGroup>();
        if (group == null) group = slot.gameObject.AddComponent<CanvasGroup>();
        group.alpha = visible ? 1f : 0f;
        group.interactable = visible;      // also removes it from the navigation
        group.blocksRaycasts = visible;
    }

    private void Choose(CardDefinition card)
    {
        if (Time.unscaledTime < openedAt + PickDelay) return;
        PlaytestLog.Mark("card_picked", card.name);
        RunCards.Take(card);
        AudioManager.Play(Sfx.CardPick);
        gameObject.SetActive(false);
    }

    private void LockPlayer()
    {
        player = FindFirstObjectByType<PlayerInput>();
        if (player == null) return;
        player.DeactivateInput();
        var move = player.GetComponent<PlayerMovement>();
        if (move != null) move.ClearInput();
    }

    private void OnDisable()
    {
        if (player != null) player.ActivateInput();
    }
}