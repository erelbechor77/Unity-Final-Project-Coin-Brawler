using UnityEngine;

// An invisible trigger placed before the first obstacle of each kind.
// It raises HintReached once - the HintDisplay shows the text (e.g. "W - jump!").
public class HintTrigger : MonoBehaviour
{
    public delegate void HintHandler(string message);

    public static event HintHandler HintReached;

    [SerializeField] private string message = "";

    private bool isUsed;

    // Called by the LevelBuilder.
    public void Setup(string hintMessage)
    {
        message = hintMessage;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (isUsed || !other.CompareTag(Tags.Player) || string.IsNullOrEmpty(message))
            return;

        isUsed = true;
        HintReached?.Invoke(message);
    }
}
