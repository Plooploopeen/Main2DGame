using UnityEngine;

public class DialogueZoneTrigger : MonoBehaviour
{
    [SerializeField] DialogueResponseEvents dialogueEvents;

    [SerializeField] DialogueObject dialogue;
    [SerializeField] LayerMask triggeredBy;
    [SerializeField] bool playOnce;

    private DialogueUI dialogueUI;
    private bool hasPlayed;

    private void Start()
    {
        dialogueUI = FindFirstObjectByType<DialogueUI>();
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if ((triggeredBy.value & (1 << collision.gameObject.layer)) == 0) return;
        if (playOnce && hasPlayed) return;
        if (dialogueUI.isOpen) return;

        if (dialogueEvents != null)
        {
            dialogueUI.AddDialogueLineEvents(dialogueEvents.DialogueLineEvents);
            dialogueUI.AddResponseEvents(dialogueEvents.Events);
        }
        else
        {
            dialogueUI.AddDialogueLineEvents(null);
        }

        dialogueUI.ShowDialogue(dialogue);
        hasPlayed = true;
    }
}