using UnityEngine;
using System.Collections;

public class IntroDialogueTrigger : MonoBehaviour
{
    [SerializeField] DialogueUI dialogueUI;
    [SerializeField] DialogueObject introDialogue;

    private IEnumerator Start()
    {
        yield return null;
        dialogueUI.ShowDialogue(introDialogue);
    }
}
